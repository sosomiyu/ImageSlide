using System.Windows;
using ImageSlide.Models;
using FormsScreen = System.Windows.Forms.Screen;

namespace ImageSlide.Services;

public sealed class MonitorService
{
    public List<MonitorTarget> GetMonitors()
    {
        return FormsScreen.AllScreens
            .Select((screen, index) => new MonitorTarget
            {
                Index = index,
                DeviceName = screen.DeviceName,
                DisplayName = screen.DeviceName,
                Bounds = new Rect(screen.Bounds.Left, screen.Bounds.Top, screen.Bounds.Width, screen.Bounds.Height),
                WorkingArea = new Rect(screen.WorkingArea.Left, screen.WorkingArea.Top, screen.WorkingArea.Width, screen.WorkingArea.Height),
                IsPrimary = screen.Primary
            })
            .OrderByDescending(monitor => monitor.IsPrimary)
            .ThenBy(monitor => monitor.Bounds.Left)
            .ThenBy(monitor => monitor.Bounds.Top)
            .Select((monitor, index) => new MonitorTarget
            {
                Index = index,
                DeviceName = monitor.DeviceName,
                DisplayName = monitor.DisplayName,
                Bounds = monitor.Bounds,
                WorkingArea = monitor.WorkingArea,
                IsPrimary = monitor.IsPrimary
            })
            .ToList();
    }
}
