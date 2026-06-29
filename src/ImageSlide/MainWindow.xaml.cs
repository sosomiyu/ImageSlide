using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using ImageSlide.Models;
using ImageSlide.Services;
using Microsoft.Win32;

namespace ImageSlide;

public partial class MainWindow : Window
{
    private readonly PresetStore _presetStore = new();
    private readonly ImageCatalog _catalog = new();
    private readonly MonitorService _monitorService = new();
    private readonly ObservableCollection<ImageSlidePreset> _presets = [];
    private bool _loading;

    private ImageSlidePreset? SelectedPreset => PresetList.SelectedItem as ImageSlidePreset;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        var presets = await _presetStore.LoadAsync();
        foreach (var preset in presets)
        {
            _presets.Add(preset);
        }

        PresetList.ItemsSource = _presets;
        PresetList.SelectedIndex = 0;
        StatusText.Text = $"Presets saved to {_presetStore.StorePath}";
    }

    private void PresetList_SelectionChanged(object sender, SelectionChangedEventArgs e) => LoadPresetIntoForm();

    private void LoadPresetIntoForm()
    {
        if (SelectedPreset is not { } preset)
        {
            return;
        }

        _loading = true;
        PresetNameBox.Text = preset.Name;
        FolderList.ItemsSource = null;
        FolderList.ItemsSource = preset.SourceFolders;
        SlideSecondsBox.Text = preset.SlideSeconds.ToString();
        TransitionBox.Text = preset.TransitionMilliseconds.ToString();
        MinImagesBox.Text = preset.MinImagesPerSlide.ToString();
        MaxImagesBox.Text = preset.MaxImagesPerSlide.ToString();
        ShuffleCheck.IsChecked = preset.Shuffle;
        ShowClockCheck.IsChecked = preset.ShowClock;
        ShowDateCheck.IsChecked = preset.ShowDate;
        ShowFileNameCheck.IsChecked = preset.ShowFileName;
        SoftBackdropCheck.IsChecked = preset.UseSoftBackdrop;
        PanSpeedSlider.Value = preset.PanSpeed;
        SubtleMotionCheck.IsChecked = preset.UseSubtleMotion;
        SubtleMotionSpeedSlider.Value = preset.SubtleMotionSpeed;
        LayoutStyleBox.SelectedIndex = preset.LayoutStyle switch
        {
            CollageLayoutStyle.VerticalStrip => 1,
            _ => 0
        };
        DisplayEffectBox.SelectedIndex = preset.DisplayEffect switch
        {
            DisplayEffect.ScaleToFitCenter => 1,
            DisplayEffect.CropToFitCenter => 2,
            DisplayEffect.Pan => 3,
            DisplayEffect.Zoom => 4,
            DisplayEffect.SmartFocus => 5,
            _ => 0
        };
        FitModeBox.SelectedIndex = preset.FitMode switch
        {
            ImageFitMode.Contain => 1,
            ImageFitMode.FillCenter => 2,
            _ => 0
        };
        _loading = false;
        UpdateConditionalControls();
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        ApplyFormToPreset();
        await SavePresetsAsync("Saved.");
    }

    private void NewPreset_Click(object sender, RoutedEventArgs e)
    {
        var preset = new ImageSlidePreset { Name = $"Preset {_presets.Count + 1}" };
        _presets.Add(preset);
        PresetList.SelectedItem = preset;
    }

    private void DuplicatePreset_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPreset is not { } source)
        {
            return;
        }

        ApplyFormToPreset();
        var copy = new ImageSlidePreset
        {
            Name = $"{source.Name} Copy",
            SourceFolders = source.SourceFolders
                .Select(folder => new ImageSourceFolder
                {
                    Path = folder.Path,
                    IncludeSubfolders = folder.IncludeSubfolders,
                    Enabled = folder.Enabled
                })
                .ToList(),
            SlideSeconds = source.SlideSeconds,
            TransitionMilliseconds = source.TransitionMilliseconds,
            MinImagesPerSlide = source.MinImagesPerSlide,
            MaxImagesPerSlide = source.MaxImagesPerSlide,
            LayoutStyle = source.LayoutStyle,
            FitMode = source.FitMode,
            DisplayEffect = source.DisplayEffect,
            PanSpeed = source.PanSpeed,
            UseSubtleMotion = source.UseSubtleMotion,
            SubtleMotionSpeed = source.SubtleMotionSpeed,
            MaxUpscale = source.MaxUpscale,
            UseSoftBackdrop = source.UseSoftBackdrop,
            Shuffle = source.Shuffle,
            ShowClock = source.ShowClock,
            ShowDate = source.ShowDate,
            ShowFileName = source.ShowFileName,
            OverlayPlacement = source.OverlayPlacement
        };

        _presets.Add(copy);
        PresetList.SelectedItem = copy;
    }

    private async void AddRecommended_Click(object sender, RoutedEventArgs e)
    {
        var sourceFolders = SelectedPreset?.SourceFolders
            .Select(folder => new ImageSourceFolder
            {
                Path = folder.Path,
                IncludeSubfolders = folder.IncludeSubfolders,
                Enabled = folder.Enabled
            })
            .ToList() ?? [];

        if (sourceFolders.Count == 0)
        {
            var pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            sourceFolders.Add(new ImageSourceFolder
            {
                Path = pictures,
                IncludeSubfolders = true,
                Enabled = Directory.Exists(pictures)
            });
        }

        var recommended = CreateRecommendedPresets(sourceFolders)
            .Where(candidate => _presets.All(existing => !string.Equals(existing.Name, candidate.Name, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        foreach (var preset in recommended)
        {
            _presets.Add(preset);
        }

        if (recommended.Count > 0)
        {
            PresetList.SelectedItem = recommended[0];
            await SavePresetsAsync($"Added {recommended.Count} recommended presets.");
        }
        else
        {
            StatusText.Text = "Recommended presets already exist.";
        }
    }

    private async void DeletePreset_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPreset is not { } preset || _presets.Count <= 1)
        {
            StatusText.Text = "Keep at least one preset.";
            return;
        }

        _presets.Remove(preset);
        PresetList.SelectedIndex = 0;
        await SavePresetsAsync("Preset deleted.");
    }

    private void AddFolder_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPreset is not { } preset)
        {
            return;
        }

        var dialog = new OpenFolderDialog
        {
            Title = "Choose an image folder",
            Multiselect = true
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        foreach (var folder in dialog.FolderNames)
        {
            if (preset.SourceFolders.Any(existing => string.Equals(existing.Path, folder, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            preset.SourceFolders.Add(new ImageSourceFolder
            {
                Path = folder,
                IncludeSubfolders = IncludeSubfoldersCheck.IsChecked == true
            });
        }

        LoadPresetIntoForm();
    }

    private void RemoveFolder_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPreset is not { } preset || FolderList.SelectedItem is not ImageSourceFolder folder)
        {
            return;
        }

        preset.SourceFolders.Remove(folder);
        LoadPresetIntoForm();
    }

    private async void Scan_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPreset is not { } preset)
        {
            return;
        }

        ApplyFormToPreset();
        StatusText.Text = "Scanning images...";
        var assets = await _catalog.ScanAsync(preset);
        StatusText.Text = $"Found {assets.Count:n0} supported images.";
    }

    private async void Start_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPreset is not { } preset)
        {
            return;
        }

        ApplyFormToPreset();
        await SavePresetsAsync("Saved before playback.");
        StatusText.Text = "Preparing slideshow...";
        var assets = await _catalog.ScanAsync(preset);
        if (assets.Count == 0)
        {
            StatusText.Text = "No supported images found in enabled folders.";
            return;
        }

        var monitors = _monitorService.GetMonitors();
        var selection = monitors.Count <= 1
            ? new MonitorSelectionResult(monitors, false)
            : ShowMonitorSelection(monitors);

        if (selection is null || selection.Targets.Count == 0)
        {
            StatusText.Text = "Playback cancelled.";
            return;
        }

        var players = new List<SlideshowWindow>();
        var assetSets = SplitAssetsForTargets(assets, selection.Targets.Count);
        for (var i = 0; i < selection.Targets.Count; i++)
        {
            var target = selection.Targets[i];
            var targetAssets = selection.UseAllMonitors ? assetSets[i] : assets;
            var player = new SlideshowWindow(preset, targetAssets, target)
            {
                Owner = this
            };
            players.Add(player);
        }

        Hide();
        foreach (var player in players.Skip(1))
        {
            player.Show();
        }

        players[0].ShowDialog();
        foreach (var player in players.Skip(1).Where(player => player.IsVisible))
        {
            player.Close();
        }

        Show();
        StatusText.Text = $"Playback ended. {assets.Count:n0} images available.";
    }

    private MonitorSelectionResult? ShowMonitorSelection(IReadOnlyList<MonitorTarget> monitors)
    {
        var dialog = new MonitorSelectionWindow(monitors)
        {
            Owner = this
        };

        return dialog.ShowDialog() == true ? dialog.SelectionResult : null;
    }

    private static List<List<ImageAsset>> SplitAssetsForTargets(IReadOnlyList<ImageAsset> assets, int targetCount)
    {
        var result = Enumerable.Range(0, targetCount).Select(_ => new List<ImageAsset>()).ToList();
        for (var i = 0; i < assets.Count; i++)
        {
            result[i % targetCount].Add(assets[i]);
        }

        foreach (var targetAssets in result.Where(targetAssets => targetAssets.Count == 0))
        {
            targetAssets.AddRange(assets);
        }

        return result;
    }

    private void PresetNameBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_loading || SelectedPreset is not { } preset)
        {
            return;
        }

        preset.Name = string.IsNullOrWhiteSpace(PresetNameBox.Text) ? "Untitled Preset" : PresetNameBox.Text.Trim();
        PresetList.Items.Refresh();
    }

    private void NumberSetting_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_loading)
        {
            ApplyFormToPreset();
        }
    }

    private void BooleanSetting_Changed(object sender, RoutedEventArgs e)
    {
        if (!_loading)
        {
            ApplyFormToPreset();
        }
    }

    private void OptionBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_loading)
        {
            ApplyFormToPreset();
            UpdateConditionalControls();
        }
    }

    private void PanSpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_loading)
        {
            ApplyFormToPreset();
        }
    }

    private void SubtleMotionCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (!_loading)
        {
            ApplyFormToPreset();
            UpdateConditionalControls();
        }
    }

    private void SubtleMotionSpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_loading)
        {
            ApplyFormToPreset();
        }
    }

    private void ApplyFormToPreset()
    {
        if (_loading || SelectedPreset is not { } preset)
        {
            return;
        }

        preset.Name = string.IsNullOrWhiteSpace(PresetNameBox.Text) ? "Untitled Preset" : PresetNameBox.Text.Trim();
        preset.SlideSeconds = Clamp(ReadInt(SlideSecondsBox.Text, preset.SlideSeconds), 2, 3600);
        preset.TransitionMilliseconds = Clamp(ReadInt(TransitionBox.Text, preset.TransitionMilliseconds), 0, 5000);
        preset.MinImagesPerSlide = Clamp(ReadInt(MinImagesBox.Text, preset.MinImagesPerSlide), 1, 8);
        preset.MaxImagesPerSlide = Clamp(ReadInt(MaxImagesBox.Text, preset.MaxImagesPerSlide), preset.MinImagesPerSlide, 8);
        preset.LayoutStyle = LayoutStyleBox.SelectedIndex == 1 ? CollageLayoutStyle.VerticalStrip : CollageLayoutStyle.Mix;
        preset.DisplayEffect = DisplayEffectBox.SelectedIndex switch
        {
            1 => DisplayEffect.ScaleToFitCenter,
            2 => DisplayEffect.CropToFitCenter,
            3 => DisplayEffect.Pan,
            4 => DisplayEffect.Zoom,
            5 => DisplayEffect.SmartFocus,
            _ => DisplayEffect.Focus
        };
        preset.PanSpeed = Clamp((int)Math.Round(PanSpeedSlider.Value), 5, 100);
        preset.UseSubtleMotion = SubtleMotionCheck.IsChecked == true;
        preset.SubtleMotionSpeed = Clamp((int)Math.Round(SubtleMotionSpeedSlider.Value), 5, 100);
        preset.Shuffle = ShuffleCheck.IsChecked == true;
        preset.ShowClock = ShowClockCheck.IsChecked == true;
        preset.ShowDate = ShowDateCheck.IsChecked == true;
        preset.ShowFileName = ShowFileNameCheck.IsChecked == true;
        preset.UseSoftBackdrop = SoftBackdropCheck.IsChecked == true;
        preset.FitMode = FitModeBox.SelectedIndex switch
        {
            1 => ImageFitMode.Contain,
            2 => ImageFitMode.FillCenter,
            _ => ImageFitMode.SmartCrop
        };
    }

    private async Task SavePresetsAsync(string status)
    {
        await _presetStore.SaveAsync(_presets);
        StatusText.Text = status;
    }

    private void UpdateConditionalControls()
    {
        if (PanSpeedPanel is null ||
            SubtleMotionCheck is null ||
            SubtleMotionPanel is null ||
            FitModeHelpText is null ||
            DisplayEffectBox is null ||
            FitModeBox is null)
        {
            return;
        }

        var effect = DisplayEffectBox.SelectedIndex switch
        {
            1 => DisplayEffect.ScaleToFitCenter,
            2 => DisplayEffect.CropToFitCenter,
            3 => DisplayEffect.Pan,
            4 => DisplayEffect.Zoom,
            5 => DisplayEffect.SmartFocus,
            _ => DisplayEffect.Focus
        };

        PanSpeedPanel.Visibility = effect == DisplayEffect.Pan ? Visibility.Visible : Visibility.Collapsed;
        SubtleMotionCheck.Visibility = effect == DisplayEffect.Pan ? Visibility.Collapsed : Visibility.Visible;
        SubtleMotionPanel.Visibility = effect != DisplayEffect.Pan && SubtleMotionCheck.IsChecked == true
            ? Visibility.Visible
            : Visibility.Collapsed;

        FitModeHelpText.Text = FitModeBox.SelectedIndex switch
        {
            1 => "Contain: shows the whole image. It may leave empty space, usually filled by the soft backdrop option.",
            2 => "FillCenter: fills each slot from the center. This gives a full look but can crop edges.",
            _ => "SmartCrop: fills only when crop loss and upscale are acceptable; otherwise preserves the image with a soft backdrop."
        };
    }

    private static int ReadInt(string text, int fallback) => int.TryParse(text, out var value) ? value : fallback;
    private static int Clamp(int value, int min, int max) => Math.Min(Math.Max(value, min), max);

    private static List<ImageSlidePreset> CreateRecommendedPresets(List<ImageSourceFolder> folders)
    {
        List<ImageSourceFolder> CloneFolders() => folders
            .Select(folder => new ImageSourceFolder
            {
                Path = folder.Path,
                IncludeSubfolders = folder.IncludeSubfolders,
                Enabled = folder.Enabled
            })
            .ToList();

        return
        [
            new ImageSlidePreset
            {
                Name = "Lock Screen Mix",
                SourceFolders = CloneFolders(),
                LayoutStyle = CollageLayoutStyle.Mix,
                DisplayEffect = DisplayEffect.Zoom,
                UseSubtleMotion = true,
                SubtleMotionSpeed = 22,
                MinImagesPerSlide = 2,
                MaxImagesPerSlide = 5,
                SlideSeconds = 12,
                TransitionMilliseconds = 750,
                ShowClock = true,
                ShowDate = true
            },
            new ImageSlidePreset
            {
                Name = "Wide Monitor Calm",
                SourceFolders = CloneFolders(),
                LayoutStyle = CollageLayoutStyle.VerticalStrip,
                DisplayEffect = DisplayEffect.Zoom,
                UseSubtleMotion = true,
                SubtleMotionSpeed = 18,
                MinImagesPerSlide = 3,
                MaxImagesPerSlide = 4,
                SlideSeconds = 14,
                TransitionMilliseconds = 800,
                ShowClock = true,
                ShowDate = true
            },
            new ImageSlidePreset
            {
                Name = "Photo Frame Pan",
                SourceFolders = CloneFolders(),
                LayoutStyle = CollageLayoutStyle.Mix,
                DisplayEffect = DisplayEffect.Pan,
                PanSpeed = 28,
                UseSubtleMotion = false,
                MinImagesPerSlide = 1,
                MaxImagesPerSlide = 3,
                SlideSeconds = 16,
                TransitionMilliseconds = 900,
                ShowClock = true,
                ShowDate = true
            },
            new ImageSlidePreset
            {
                Name = "Portrait Friendly",
                SourceFolders = CloneFolders(),
                LayoutStyle = CollageLayoutStyle.VerticalStrip,
                DisplayEffect = DisplayEffect.Focus,
                UseSoftBackdrop = true,
                UseSubtleMotion = false,
                MinImagesPerSlide = 3,
                MaxImagesPerSlide = 5,
                SlideSeconds = 12,
                TransitionMilliseconds = 700,
                ShowClock = true,
                ShowDate = true
            }
        ];
    }
}
