using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ImageSlide.Models;
using ImageSlide.Services;
using Image = System.Windows.Controls.Image;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using Point = System.Windows.Point;
using Size = System.Windows.Size;
using HorizontalAlignment = System.Windows.HorizontalAlignment;

namespace ImageSlide;

public partial class SlideshowWindow : Window
{
    private readonly ImageSlidePreset _preset;
    private readonly List<ImageAsset> _assets;
    private readonly MonitorTarget? _monitorTarget;
    private readonly CollagePlanner _planner = new();
    private readonly DispatcherTimer _slideTimer = new();
    private readonly DispatcherTimer _clockTimer = new();
    private readonly Random _random = new();
    private int _cursor;
    private int _layoutVariant;
    private bool _paused;
    private bool _transitioning;
    private IReadOnlyList<ImageAsset> _currentSlideAssets = [];

    public SlideshowWindow(ImageSlidePreset preset, IReadOnlyList<ImageAsset> assets, MonitorTarget? monitorTarget = null)
    {
        InitializeComponent();
        _preset = preset;
        _assets = preset.Shuffle ? assets.OrderBy(_ => _random.Next()).ToList() : assets.ToList();
        _monitorTarget = monitorTarget;

        _slideTimer.Interval = TimeSpan.FromSeconds(Math.Max(2, preset.SlideSeconds));
        _slideTimer.Tick += (_, _) => BeginNextSlide();

        _clockTimer.Interval = TimeSpan.FromSeconds(1);
        _clockTimer.Tick += (_, _) => UpdateOverlay();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        ApplyMonitorTarget();
        RenderSlide(SelectNextSlideAssets());
        UpdateOverlay();
        _slideTimer.Start();
        _clockTimer.Start();
    }

    private void ApplyMonitorTarget()
    {
        if (_monitorTarget is null)
        {
            return;
        }

        WindowState = WindowState.Normal;
        Left = _monitorTarget.Bounds.Left;
        Top = _monitorTarget.Bounds.Top;
        Width = _monitorTarget.Bounds.Width;
        Height = _monitorTarget.Bounds.Height;
        WindowState = WindowState.Maximized;
    }

    private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_currentSlideAssets.Count > 0)
        {
            RenderSlide(_currentSlideAssets);
        }
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                Close();
                break;
            case Key.Space:
                TogglePause();
                break;
            case Key.Right:
            case Key.Down:
                BeginNextSlide();
                break;
            case Key.Left:
            case Key.Up:
                BeginPreviousSlide();
                break;
        }
    }

    private void TogglePause()
    {
        _paused = !_paused;
        PausedPanel.Visibility = _paused ? Visibility.Visible : Visibility.Collapsed;
        if (_paused)
        {
            _slideTimer.Stop();
        }
        else
        {
            _slideTimer.Start();
        }
    }

    private void BeginNextSlide()
    {
        if (_assets.Count == 0 || _transitioning)
        {
            return;
        }

        BeginSlideTransition(SelectNextSlideAssets());
    }

    private IReadOnlyList<ImageAsset> SelectNextSlideAssets()
    {
        var count = PickSlideImageCount();
        var selected = new List<ImageAsset>();
        for (var i = 0; i < count; i++)
        {
            selected.Add(_assets[_cursor]);
            _cursor = (_cursor + 1) % _assets.Count;
        }

        return selected;
    }

    private void BeginPreviousSlide()
    {
        if (_assets.Count == 0 || _transitioning)
        {
            return;
        }

        var count = PickSlideImageCount();
        _cursor = ((_cursor - count * 2) % _assets.Count + _assets.Count) % _assets.Count;
        BeginSlideTransition(SelectNextSlideAssets());
    }

    private void BeginSlideTransition(IReadOnlyList<ImageAsset> nextAssets)
    {
        var durationMs = Math.Clamp(_preset.TransitionMilliseconds, 0, 5000);
        if (durationMs == 0 || SlideCanvas.Children.Count == 0)
        {
            RenderSlide(nextAssets);
            return;
        }

        _transitioning = true;
        var half = TimeSpan.FromMilliseconds(Math.Max(80, durationMs / 2));
        var fadeOut = new DoubleAnimation(0, half)
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
        };
        fadeOut.Completed += (_, _) =>
        {
            RenderSlide(nextAssets);
            var fadeIn = new DoubleAnimation(1, half)
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
            };
            fadeIn.Completed += (_, _) => _transitioning = false;
            SlideCanvas.BeginAnimation(OpacityProperty, fadeIn);
        };

        SlideCanvas.BeginAnimation(OpacityProperty, fadeOut);
    }

    private int PickSlideImageCount()
    {
        var min = Math.Clamp(_preset.MinImagesPerSlide, 1, 8);
        var max = Math.Clamp(_preset.MaxImagesPerSlide, min, Math.Min(8, _assets.Count));
        return _random.Next(min, max + 1);
    }

    private void RenderSlide(IReadOnlyList<ImageAsset> slideAssets)
    {
        _currentSlideAssets = slideAssets;
        SlideCanvas.Children.Clear();

        var canvasSize = new Size(ActualWidth, ActualHeight);
        var slots = _planner.Plan(canvasSize, slideAssets, _layoutVariant++, _preset.LayoutStyle);
        foreach (var slot in slots)
        {
            var asset = slideAssets[slot.AssetIndex];
            var element = CreateImageElement(asset, slot.Bounds);
            Canvas.SetLeft(element, slot.Bounds.Left);
            Canvas.SetTop(element, slot.Bounds.Top);
            SlideCanvas.Children.Add(element);
        }

        UpdateOverlay();
    }

    private FrameworkElement CreateImageElement(ImageAsset asset, Rect bounds)
    {
        var border = new Border
        {
            Width = bounds.Width,
            Height = bounds.Height,
            Background = Brushes.Black,
            ClipToBounds = true,
            CornerRadius = new CornerRadius(0),
            SnapsToDevicePixels = true
        };

        var bitmap = LoadBitmap(asset.Path);
        if (bitmap is null)
        {
            border.Child = new TextBlock
            {
                Text = asset.FileName,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            return border;
        }

        return _preset.DisplayEffect switch
        {
            DisplayEffect.ScaleToFitCenter => CreatePreservedSlot(border, asset, bitmap, bounds, showBackdrop: _preset.UseSoftBackdrop),
            DisplayEffect.CropToFitCenter => CreateCropSlot(border, bitmap),
            DisplayEffect.Pan => CreatePanSlot(border, asset, bitmap, bounds),
            DisplayEffect.Zoom => CreateZoomSlot(border, bitmap),
            DisplayEffect.Focus => ShouldPreserveImage(asset, bounds)
                ? CreatePreservedSlot(border, asset, bitmap, bounds, showBackdrop: _preset.UseSoftBackdrop)
                : CreateCropSlot(border, bitmap),
            DisplayEffect.SmartFocus => ShouldPreserveImage(asset, bounds)
                ? CreatePreservedSlot(border, asset, bitmap, bounds, showBackdrop: _preset.UseSoftBackdrop)
                : CreateCropSlot(border, bitmap),
            _ => CreateCropSlot(border, bitmap)
        };
    }

    private Border CreateCropSlot(Border border, BitmapImage bitmap)
    {
        border.Child = CreateFilledImageLayer(bitmap, border.Width, border.Height, applySubtleMotion: true).Container;
        return border;
    }

    private Border CreatePreservedSlot(Border border, ImageAsset asset, BitmapImage bitmap, Rect bounds, bool showBackdrop)
    {
        border.Child = CreatePreservedImageLayer(asset, bitmap, bounds, showBackdrop);
        return border;
    }

    private Border CreatePanSlot(Border border, ImageAsset asset, BitmapImage bitmap, Rect bounds)
    {
        var fillScale = Math.Max(bounds.Width / asset.PixelWidth, bounds.Height / asset.PixelHeight);
        var renderedWidth = Math.Max(bounds.Width, asset.PixelWidth * fillScale);
        var renderedHeight = Math.Max(bounds.Height, asset.PixelHeight * fillScale);
        var overflowX = Math.Max(0, renderedWidth - bounds.Width);
        var overflowY = Math.Max(0, renderedHeight - bounds.Height);

        if (overflowX < 2 && overflowY < 2)
        {
            return CreateZoomSlot(border, bitmap);
        }

        var canvas = new Canvas
        {
            Width = bounds.Width,
            Height = bounds.Height,
            ClipToBounds = true
        };

        var image = new Image
        {
            Source = bitmap,
            Width = renderedWidth,
            Height = renderedHeight,
            Stretch = Stretch.Fill,
            SnapsToDevicePixels = true
        };

        Canvas.SetLeft(image, -overflowX / 2);
        Canvas.SetTop(image, -overflowY / 2);
        canvas.Children.Add(image);
        border.Child = canvas;

        Dispatcher.BeginInvoke(() => BeginPanAnimation(image, bounds, overflowX, overflowY));
        return border;
    }

    private Border CreateZoomSlot(Border border, BitmapImage bitmap)
    {
        var layer = CreateFilledImageLayer(bitmap, border.Width, border.Height, applySubtleMotion: _preset.UseSubtleMotion);
        border.Child = layer.Container;
        var scale = layer.Scale;

        var duration = TimeSpan.FromSeconds(Math.Max(2, _preset.SlideSeconds));
        var from = scale.ScaleX;
        var to = Math.Max(from + 0.035, 1.07);
        var animation = new DoubleAnimation(from, to, duration)
        {
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
        return border;
    }

    private FilledImageLayer CreateFilledImageLayer(BitmapImage bitmap, double width, double height, bool applySubtleMotion)
    {
        var canvas = new Canvas
        {
            Width = width,
            Height = height,
            ClipToBounds = true
        };

        var fillScale = Math.Max(width / bitmap.PixelWidth, height / bitmap.PixelHeight);
        var renderedWidth = Math.Max(width, bitmap.PixelWidth * fillScale);
        var renderedHeight = Math.Max(height, bitmap.PixelHeight * fillScale);
        var image = new Image
        {
            Source = bitmap,
            Width = renderedWidth,
            Height = renderedHeight,
            Stretch = Stretch.Fill,
            SnapsToDevicePixels = true,
            RenderTransformOrigin = new Point(0.5, 0.5)
        };

        var scale = new ScaleTransform(1.0, 1.0);
        image.RenderTransform = scale;
        Canvas.SetLeft(image, -(renderedWidth - width) / 2);
        Canvas.SetTop(image, -(renderedHeight - height) / 2);
        canvas.Children.Add(image);

        if (applySubtleMotion)
        {
            ApplySubtleMotion(scale);
        }

        return new FilledImageLayer(canvas, scale);
    }

    private void BeginPanAnimation(Image image, Rect bounds, double overflowX, double overflowY)
    {
        var speedFactor = Math.Clamp(_preset.PanSpeed / 50.0, 0.2, 2.0);
        var duration = TimeSpan.FromSeconds(Math.Max(2, _preset.SlideSeconds) / speedFactor);

        if (overflowX >= overflowY && overflowX > 1)
        {
            image.BeginAnimation(
                Canvas.LeftProperty,
                new DoubleAnimation(0, -overflowX, duration)
                {
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever,
                    EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                });
        }
        else if (overflowY > 1)
        {
            image.BeginAnimation(
                Canvas.TopProperty,
                new DoubleAnimation(0, -overflowY, duration)
                {
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever,
                    EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                });
        }
    }

    private bool ShouldPreserveImage(ImageAsset asset, Rect bounds)
    {
        if (_preset.DisplayEffect == DisplayEffect.ScaleToFitCenter || _preset.FitMode == ImageFitMode.Contain)
        {
            return true;
        }

        if (_preset.DisplayEffect is DisplayEffect.CropToFitCenter or DisplayEffect.Pan or DisplayEffect.Zoom ||
            _preset.FitMode == ImageFitMode.FillCenter)
        {
            return false;
        }

        var fillScale = Math.Max(bounds.Width / asset.PixelWidth, bounds.Height / asset.PixelHeight);
        var visibleWidth = Math.Min(asset.PixelWidth, bounds.Width / fillScale);
        var visibleHeight = Math.Min(asset.PixelHeight, bounds.Height / fillScale);
        var visibleFraction = (visibleWidth * visibleHeight) / Math.Max(1, asset.PixelWidth * asset.PixelHeight);
        var cropLoss = 1 - visibleFraction;

        var slotRatio = bounds.Height <= 0 ? 1 : bounds.Width / bounds.Height;
        var aspectMismatch = Math.Max(slotRatio / asset.AspectRatio, asset.AspectRatio / slotRatio);
        var upscaleLimit = Math.Max(1.05, _preset.MaxUpscale);

        return cropLoss > 0.28 || aspectMismatch > 1.9 || fillScale > upscaleLimit;
    }

    private UIElement CreatePreservedImageLayer(ImageAsset asset, BitmapImage bitmap, Rect bounds, bool showBackdrop)
    {
        var grid = new Grid
        {
            Width = bounds.Width,
            Height = bounds.Height,
            Background = Brushes.Black,
            ClipToBounds = true
        };

        if (showBackdrop)
        {
            var backdrop = CreateFilledImageLayer(bitmap, bounds.Width, bounds.Height, applySubtleMotion: false).Container;
            backdrop.Opacity = 0.38;
            backdrop.Effect = new BlurEffect { Radius = 26 };
            backdrop.RenderTransform = new ScaleTransform(1.08, 1.08);
            backdrop.RenderTransformOrigin = new Point(0.5, 0.5);
            grid.Children.Add(backdrop);

            grid.Children.Add(new Border
            {
                Width = bounds.Width,
                Height = bounds.Height,
                Background = new SolidColorBrush(Color.FromArgb(84, 0, 0, 0))
            });
        }

        var image = new Image
        {
            Source = bitmap,
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            SnapsToDevicePixels = true
        };

        ApplySubtleMotion(image);
        image.MaxWidth = bounds.Width;
        image.MaxHeight = bounds.Height;
        grid.Children.Add(image);

        return grid;
    }

    private void ApplySubtleMotion(Image image)
    {
        if (!_preset.UseSubtleMotion || _preset.DisplayEffect == DisplayEffect.Pan)
        {
            return;
        }

        image.RenderTransformOrigin = new Point(0.5, 0.5);
        var scale = image.RenderTransform as ScaleTransform ?? new ScaleTransform(1.0, 1.0);
        image.RenderTransform = scale;

        var speed = Math.Clamp(_preset.SubtleMotionSpeed / 50.0, 0.2, 2.0);
        var target = 1.012 + (Math.Clamp(_preset.SubtleMotionSpeed, 5, 100) / 100.0 * 0.035);
        var duration = TimeSpan.FromSeconds(Math.Max(3, _preset.SlideSeconds) / speed);
        var animation = new DoubleAnimation(1.0, target, duration)
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };

        scale.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
    }

    private void ApplySubtleMotion(ScaleTransform scale)
    {
        if (!_preset.UseSubtleMotion || _preset.DisplayEffect == DisplayEffect.Pan)
        {
            return;
        }

        var speed = Math.Clamp(_preset.SubtleMotionSpeed / 50.0, 0.2, 2.0);
        var target = 1.012 + (Math.Clamp(_preset.SubtleMotionSpeed, 5, 100) / 100.0 * 0.035);
        var duration = TimeSpan.FromSeconds(Math.Max(3, _preset.SlideSeconds) / speed);
        var animation = new DoubleAnimation(1.0, target, duration)
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };

        scale.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
    }

    private AlignmentY PickVerticalAlignment(ImageAsset asset, Rect bounds)
    {
        if (_preset.FitMode == ImageFitMode.FillCenter)
        {
            return AlignmentY.Center;
        }

        var slotRatio = bounds.Height <= 0 ? 1 : bounds.Width / bounds.Height;
        if (asset.IsPortrait && slotRatio > asset.AspectRatio * 1.25)
        {
            return AlignmentY.Top;
        }

        return AlignmentY.Center;
    }

    private void UpdateOverlay()
    {
        OverlayPanel.Visibility = _preset.ShowClock || _preset.ShowDate || _preset.ShowFileName
            ? Visibility.Visible
            : Visibility.Collapsed;

        var now = DateTime.Now;
        ClockText.Visibility = _preset.ShowClock ? Visibility.Visible : Visibility.Collapsed;
        DateText.Visibility = _preset.ShowDate ? Visibility.Visible : Visibility.Collapsed;
        FileNameText.Visibility = _preset.ShowFileName ? Visibility.Visible : Visibility.Collapsed;
        ClockText.Text = now.ToString("HH:mm");
        DateText.Text = now.ToString("yyyy-MM-dd dddd");
        FileNameText.Text = _currentSlideAssets.Count == 0
            ? ""
            : string.Join("  |  ", _currentSlideAssets.Select(asset => asset.FileName));
    }

    private static BitmapImage? LoadBitmap(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                return null;
            }

            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            bitmap.UriSource = new Uri(path);
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch
        {
            return null;
        }
    }

    private sealed record FilledImageLayer(Canvas Container, ScaleTransform Scale);
}
