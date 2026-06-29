namespace ImageSlide.Models;

public sealed class ImageAsset
{
    public required string Path { get; init; }
    public int PixelWidth { get; init; }
    public int PixelHeight { get; init; }
    public DateTime? TakenAt { get; init; }
    public string? LocationLabel { get; init; }

    public double AspectRatio => PixelHeight <= 0 ? 1 : (double)PixelWidth / PixelHeight;
    public bool IsPortrait => PixelHeight > PixelWidth;
    public bool IsLandscape => PixelWidth >= PixelHeight;
    public string FileName => System.IO.Path.GetFileName(Path);
}
