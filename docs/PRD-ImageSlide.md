---
project: image_slide
date: 2026-05-24
authoring_agent: Codex
agent: codex
source_workspace: E:\codexWork\image_slide
---

# ImageSlide Initial Product Direction

## Product Intent

Build a Windows 10+ desktop application that behaves like an always-on digital photo frame for a PC display. It is not intended to replace the Windows lock screen. The app should run as a full-screen viewer while the PC is on, automatically composing one or more images into a screen-sized collage and advancing over time.

## References

- Windows lock screen slideshow supports multiple folders and slideshow settings, but its collage behavior is not exposed as a controllable public layout engine.
- Fotoo for Android is a useful reference for digital photo frame behavior: local/cloud photo sources, display and transition effects, clock/weather/time overlays, photo metadata overlays, scheduled playback, and screensaver-style autoplay.

## Core Requirements

- Full-screen Windows 10+ slideshow application.
- Multiple source folders per preset.
- Include/exclude subfolders per source folder.
- Preset create, edit, delete, duplicate, import, and export.
- Automatic collage generation that fits the current monitor resolution.
- Each slide can contain one image or multiple images.
- Avoid meaningless cropping by using aspect ratio analysis, focal-region detection, and crop-loss scoring.
- Support broad image formats, starting with JPG, PNG, BMP, TIFF, GIF still frame, and WebP; consider HEIC/AVIF/RAW as extended support.
- Overlay options: clock, date, weather, temperature, photo metadata, filename/path, optional text style and placement.
- Exit controls: ESC exits playback, plus optional pause/play, next/previous, settings shortcut, and mouse/keyboard idle behavior.

## Suggested MVP

- WPF/.NET desktop application.
- Local folder-only sources.
- JSON-based preset storage.
- Full-screen slideshow mode on selected monitor.
- 1-5 image automatic layouts.
- Fit/contain and smart-crop display policies.
- Clock/date overlay.
- ESC to exit, Space to pause, arrow keys for previous/next.

## Differentiators

The main differentiator over Fotoo-like digital frames is a layout engine that composes multiple images into a natural collage per slide while preserving important visual content.

## Open Design Questions

- Whether weather should use Open-Meteo, Windows location, manual city, or pluggable provider.
- Whether to support true Windows `.scr` screensaver packaging in v1 or keep it as a normal app with idle auto-start.
- Whether face/object detection should be local-only lightweight inference or purely heuristic in MVP.
