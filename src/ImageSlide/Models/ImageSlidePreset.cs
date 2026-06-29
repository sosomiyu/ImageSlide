namespace ImageSlide.Models;

public sealed class ImageSlidePreset
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "New Preset";
    public List<ImageSourceFolder> SourceFolders { get; set; } = [];
    public int SlideSeconds { get; set; } = 12;
    public int TransitionMilliseconds { get; set; } = 650;
    public int MinImagesPerSlide { get; set; } = 1;
    public int MaxImagesPerSlide { get; set; } = 5;
    public CollageLayoutStyle LayoutStyle { get; set; } = CollageLayoutStyle.Mix;
    public ImageFitMode FitMode { get; set; } = ImageFitMode.SmartCrop;
    public DisplayEffect DisplayEffect { get; set; } = DisplayEffect.Focus;
    public int PanSpeed { get; set; } = 35;
    public bool UseSubtleMotion { get; set; } = true;
    public int SubtleMotionSpeed { get; set; } = 25;
    public double MaxUpscale { get; set; } = 1.35;
    public bool UseSoftBackdrop { get; set; } = true;
    public bool Shuffle { get; set; } = true;
    public bool ShowClock { get; set; } = true;
    public bool ShowDate { get; set; } = true;
    public bool ShowFileName { get; set; }
    public string OverlayPlacement { get; set; } = "BottomRight";
}

public sealed class ImageSourceFolder
{
    public string Path { get; set; } = "";
    public bool IncludeSubfolders { get; set; } = true;
    public bool Enabled { get; set; } = true;

    public override string ToString()
    {
        var marker = IncludeSubfolders ? " + subfolders" : "";
        return Enabled ? $"{Path}{marker}" : $"{Path}{marker} (disabled)";
    }
}

public enum ImageFitMode
{
    Contain,
    FillCenter,
    SmartCrop
}

public enum CollageLayoutStyle
{
    Mix,
    VerticalStrip
}

public enum DisplayEffect
{
    Pan,
    ScaleToFitCenter,
    CropToFitCenter,
    Zoom,
    Focus,
    SmartFocus
}
