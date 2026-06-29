# ImageSlide

ImageSlide is a Windows 10+ full-screen digital photo frame app prototype. It shows one or more local images per slide, automatically arranging them into a screen-sized collage.

## Current MVP

- WPF/.NET 8 desktop app scaffold.
- Local folder presets stored as JSON under `%APPDATA%\ImageSlide\presets.json`.
- Multiple folders per preset with optional subfolder scanning.
- Preset create, edit, duplicate, delete, save.
- Full-screen slideshow playback.
- Multi-monitor playback:
  - Single monitor systems start directly.
  - Multi-monitor systems ask which display to use.
  - `All monitors` opens one slideshow window per monitor and splits image lists per display to reduce duplicates.
- 1-5 image automatic collage layouts with less rigid, asymmetric compositions.
- Layout styles:
  - `Mix`: asymmetric collage mode.
  - `VerticalStrip`: vertical screen splits for wide monitors, useful for 3-4 side-by-side images.
- Fit modes: `SmartCrop`, `Contain`, `FillCenter`.
- Display effects:
  - `ScaleToFitCenter`: show the whole image centered at the largest size that fits the slot.
  - `CropToFitCenter`: fill the slot from the center.
  - `Pan`: crop-fill and slowly move across hidden image area.
  - `Zoom`: crop-fill with slow zoom.
  - `Focus`: smart preserve/crop heuristic.
  - `SmartFocus`: currently same smart heuristic as Focus; reserved for face detection.
- Pan speed setting.
- SmartCrop now falls back to preserved-image display when crop loss or upscale would be too aggressive.
- Optional soft backdrop behind preserved images.
- Configurable transition duration between slides.
- Collage slots touch edge-to-edge without visible divider gaps.
- Crop/Zoom/Focus fill rendering now uses an explicit oversized clipped image layer for cleaner slot coverage.
- Mix layout matches portrait/landscape images to portrait/landscape slots where possible.
- Overlay-style nested collage slots were removed.
- Optional subtle center zoom motion for non-Pan effects, with speed control.
- Pan speed controls appear only when `Pan` is selected.
- Fit mode help text explains `SmartCrop`, `Contain`, and `FillCenter` in the UI.
- `Add Recommended` creates useful preset templates such as `Lock Screen Mix`, `Wide Monitor Calm`, `Photo Frame Pan`, and `Portrait Friendly`.
- Clock/date/file-name overlays.
- Keyboard controls:
  - `Esc`: exit playback
  - `Space`: pause/resume
  - `Right` / `Down`: next slide
  - `Left` / `Up`: previous slide

## Build

This repository targets .NET 8 Windows Desktop:

```powershell
dotnet build .\ImageSlide.sln
```

The current machine now has .NET SDK `8.0.421` installed. The solution builds successfully with zero warnings and zero errors.

Run the debug build:

```powershell
.\src\ImageSlide\bin\Debug\net8.0-windows\ImageSlide.exe
```

## Release Build

Current published executable:

```text
E:\codexWork\image_slide\publish\ImageSlide-win-x64\ImageSlide.exe
```

In the GitHub repository, the runnable app is under:

```text
publish/ImageSlide-win-x64/ImageSlide.exe
```

To update an existing PC while keeping saved presets, replace only the program folder/files. User presets are stored separately at:

```text
%APPDATA%\ImageSlide\presets.json
```

Do not delete or overwrite that `presets.json` file unless you intentionally want to reset settings.

A desktop shortcut was created at:

```text
C:\Users\Admin\OneDrive\바탕 화면\ImageSlide.lnk
```

The app icon is stored at:

```text
E:\codexWork\image_slide\src\ImageSlide\Assets\ImageSlide.ico
```

## Notes

The first version intentionally avoids external NuGet dependencies. It uses WPF/Windows Imaging Component decoding, so supported formats depend on installed Windows codecs. Broader format coverage such as HEIC, AVIF, RAW, and more reliable WebP support should be added later with a dedicated image stack such as Magick.NET.
