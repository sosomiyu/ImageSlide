---
project: image_slide
date: 2026-05-24
authoring_agent: Codex
agent: codex
source_workspace: E:\codexWork\image_slide
---

# ImageSlide MVP Architecture

## App Shape

ImageSlide is currently a WPF/.NET 8 Windows Desktop app. The app has two windows:

- `MainWindow`: preset and folder management.
- `SlideshowWindow`: borderless maximized playback surface.
- `MonitorSelectionWindow`: shown only when two or more monitors are detected at playback start.

Monitor detection uses `System.Windows.Forms.Screen` at playback start. A single-monitor system starts directly without prompting. Multi-monitor systems can select one display or all displays. In all-displays mode, ImageSlide opens one slideshow window per monitor and splits the scanned image list across monitors to reduce duplicate images appearing at the same time.

## Storage

Presets are stored as JSON at:

```text
%APPDATA%\ImageSlide\presets.json
```

The store is implemented by `PresetStore`.

## Image Catalog

`ImageCatalog` scans enabled preset folders and reads basic dimensions through WPF `BitmapDecoder`. It currently supports extensions that Windows Imaging Component can decode on the machine:

- `.jpg`, `.jpeg`, `.png`, `.bmp`, `.gif`, `.tif`, `.tiff`, `.webp`, `.wdp`, `.jxr`

Because the MVP avoids external dependencies, actual support for newer formats depends on installed Windows codecs.

## Collage Rendering

`CollagePlanner` chooses variant layouts for 1-5 images based on the playback window size. The current direction intentionally avoids rigid equal 2-way/4-way grids and uses more asymmetric magazine/lock-screen-like compositions. `SlideshowWindow` renders slots on a `Canvas`.

Layout styles:

- `Mix`: asymmetric collage mode.
- `VerticalStrip`: columns across the screen for wide monitors. This is intended for 3-4 horizontally arranged photos on ultrawide or wide displays.

Current collage gap is `0`, so adjacent photo slots touch directly. The black app background remains only behind transparent, failed, or intentionally preserved areas.

Mix layout now works in an image-first scoring pass. The slideshow selects the images for the slide, then `CollagePlanner` creates multiple layout candidates for that image count. Each candidate is scored by aspect-ratio mismatch and estimated crop loss after assigning images to their best matching slots. The lowest-score layout is used. This better matches portrait images to tall slots and landscape images to wide slots before the final render.

Nested overlay-style slots should be avoided. The 5-image and 6-image layouts use non-overlapping regions only.

Slot layouts should avoid intentional partial-height/partial-width insets. Earlier variants used slight insets for a magazine feel, but this caused visible black or underused areas with preserved/backdrop rendering. Current variants favor full rectangular coverage.

Fit modes:

- `Contain`: preserves the whole image with possible empty space.
- `FillCenter`: fills the slot from center crop.
- `SmartCrop`: heuristic mode. It fills only when crop loss and upscale are acceptable. If a slot would crop too much or force excessive enlargement, it falls back to preserved-image display.

Preserved-image display uses a centered `Uniform` image. When enabled, a blurred/softened version of the same image fills the slot background so the result still feels full-screen without cutting away important image content.

Transitions use a configurable fade duration stored in each preset as `TransitionMilliseconds`.

Display effects:

- `ScaleToFitCenter`: center the whole image without cropping, scaled up to the largest size that fits the slot. Any remaining empty axis can be filled by the soft backdrop.
- `CropToFitCenter`: fill slot by center crop.
- `Pan`: render the image larger than the clipped slot, then animate the image position from one hidden edge to the other and back. The pan axis follows the larger hidden overflow direction.
- `Zoom`: fill slot and slowly scale from 1.0 to 1.08.
- `Focus`: smart crop/preserve heuristic.
- `SmartFocus`: currently shares Focus behavior; reserved for face-detection focal placement.

Crop/Zoom/Focus fill paths use an explicit oversized image inside a clipped canvas instead of relying only on WPF `UniformToFill`. This makes edge-to-edge slot coverage more consistent with Pan.

Soft backdrops are also generated with the same oversized clipped layer helper, then blurred/dimmed. This prevents black edges caused by the backdrop image failing to fill the whole slot.

Subtle motion:

- Optional per-preset `UseSubtleMotion`.
- Disabled for `Pan` because Pan already moves across hidden image area.
- Applies a tiny centered scale animation to non-Pan images to avoid a static lock-screen-like feel.
- Speed is controlled by `SubtleMotionSpeed`.

Future smart crop should add focal-region or face detection and crop-loss scoring.

## Controls

- `Esc`: close playback.
- `Space`: pause/resume.
- Arrow keys: previous/next slide.

## Validation Status

Installed .NET SDK `8.0.421` with `winget`.

Validation command:

```powershell
dotnet build .\ImageSlide.sln
```

Result: build succeeded with zero warnings and zero errors.

Latest validation after collage and transition refinements: `dotnet build .\ImageSlide.sln` succeeded with zero warnings and zero errors.

Smoke run:

```powershell
Start-Process .\src\ImageSlide\bin\Debug\net8.0-windows\ImageSlide.exe
```

Result: `ImageSlide` process opened with the main window title `ImageSlide`.
