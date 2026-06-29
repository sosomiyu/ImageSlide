using System.Collections.Concurrent;
using System.IO;
using System.Windows.Media.Imaging;
using ImageSlide.Models;

namespace ImageSlide.Services;

public sealed class ImageCatalog
{
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff", ".webp", ".wdp", ".jxr"
    };

    public async Task<List<ImageAsset>> ScanAsync(ImageSlidePreset preset, CancellationToken cancellationToken = default)
    {
        var paths = preset.SourceFolders
            .Where(folder => folder.Enabled && System.IO.Directory.Exists(folder.Path))
            .SelectMany(EnumerateImagePaths)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var assets = new ConcurrentBag<ImageAsset>();
        await Parallel.ForEachAsync(paths, cancellationToken, async (path, token) =>
        {
            var asset = await Task.Run(() => TryReadAsset(path), token);
            if (asset is not null)
            {
                assets.Add(asset);
            }
        });

        return assets
            .OrderBy(asset => asset.Path, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static IEnumerable<string> EnumerateImagePaths(ImageSourceFolder folder)
    {
        var option = folder.IncludeSubfolders ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        try
        {
            return System.IO.Directory.EnumerateFiles(folder.Path, "*.*", option)
                .Where(path => SupportedExtensions.Contains(System.IO.Path.GetExtension(path)));
        }
        catch
        {
            return [];
        }
    }

    private static ImageAsset? TryReadAsset(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            var decoder = BitmapDecoder.Create(
                stream,
                BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile,
                BitmapCacheOption.None);

            var frame = decoder.Frames.FirstOrDefault();
            if (frame is null || frame.PixelWidth <= 0 || frame.PixelHeight <= 0)
            {
                return null;
            }

            return new ImageAsset
            {
                Path = path,
                PixelWidth = frame.PixelWidth,
                PixelHeight = frame.PixelHeight,
                TakenAt = TryReadTakenAt(frame)
            };
        }
        catch
        {
            return null;
        }
    }

    private static DateTime? TryReadTakenAt(BitmapFrame frame)
    {
        try
        {
            if (frame.Metadata is not BitmapMetadata metadata)
            {
                return null;
            }

            if (DateTime.TryParse(metadata.DateTaken, out var dateTaken))
            {
                return dateTaken;
            }

            return null;
        }
        catch
        {
            return null;
        }
    }
}
