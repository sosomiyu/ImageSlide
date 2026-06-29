using System.Windows;

namespace ImageSlide.Models;

public sealed class MonitorTarget
{
    public required string DeviceName { get; init; }
    public required string DisplayName { get; init; }
    public required Rect Bounds { get; init; }
    public required Rect WorkingArea { get; init; }
    public required bool IsPrimary { get; init; }
    public required int Index { get; init; }

    public string Description =>
        $"{Index + 1}. {(IsPrimary ? "Primary " : "")}{Bounds.Width:0} x {Bounds.Height:0} ({Bounds.Left:0}, {Bounds.Top:0})";
}
