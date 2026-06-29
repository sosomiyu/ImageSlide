using System.IO;
using System.Text.Json;
using ImageSlide.Models;

namespace ImageSlide.Services;

public sealed class PresetStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public string StorePath { get; }

    public PresetStore()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var folder = Path.Combine(appData, "ImageSlide");
        Directory.CreateDirectory(folder);
        StorePath = Path.Combine(folder, "presets.json");
    }

    public async Task<List<ImageSlidePreset>> LoadAsync()
    {
        if (!File.Exists(StorePath))
        {
            var presets = new List<ImageSlidePreset> { CreateDefaultPreset() };
            await SaveAsync(presets);
            return presets;
        }

        await using var stream = File.OpenRead(StorePath);
        var loaded = await JsonSerializer.DeserializeAsync<List<ImageSlidePreset>>(stream, JsonOptions);
        return loaded is { Count: > 0 } ? loaded : [CreateDefaultPreset()];
    }

    public async Task SaveAsync(IEnumerable<ImageSlidePreset> presets)
    {
        await using var stream = File.Create(StorePath);
        await JsonSerializer.SerializeAsync(stream, presets, JsonOptions);
    }

    private static ImageSlidePreset CreateDefaultPreset()
    {
        var pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        return new ImageSlidePreset
        {
            Name = "My Pictures",
            SourceFolders =
            [
                new ImageSourceFolder
                {
                    Path = pictures,
                    IncludeSubfolders = true,
                    Enabled = Directory.Exists(pictures)
                }
            ]
        };
    }
}
