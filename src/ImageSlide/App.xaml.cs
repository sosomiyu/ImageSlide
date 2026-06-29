using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ImageSlide.Models;
using Button = System.Windows.Controls.Button;
using CheckBox = System.Windows.Controls.CheckBox;

namespace ImageSlide;

public partial class App : System.Windows.Application
{
    private void Application_Startup(object sender, StartupEventArgs e)
    {
        if (e.Args.Contains("--self-test-monitor-selection", StringComparer.OrdinalIgnoreCase))
        {
            Dispatcher.BeginInvoke(() =>
            {
                var exitCode = RunMonitorSelectionSelfTest();
                Environment.Exit(exitCode);
            });
            return;
        }

        if (e.Args.Contains("--preview-monitor-selection", StringComparer.OrdinalIgnoreCase))
        {
            var preview = new MonitorSelectionWindow(CreateFakeMonitors());
            preview.Show();
            return;
        }

        var mainWindow = new MainWindow();
        mainWindow.Show();
    }

    private static int RunMonitorSelectionSelfTest()
    {
        var window = new MonitorSelectionWindow(CreateFakeMonitors());
        window.Show();
        window.UpdateLayout();

        var startButton = FindVisualChildren<Button>(window)
            .FirstOrDefault(button => string.Equals(button.Content?.ToString(), "Start Slideshow", StringComparison.Ordinal));

        var monitorChecks = FindVisualChildren<CheckBox>(window).Count();
        var passed = startButton is { ActualWidth: > 0, ActualHeight: > 0, IsVisible: true } && monitorChecks >= 2;
        window.Close();
        return passed ? 0 : 2;
    }

    private static List<MonitorTarget> CreateFakeMonitors()
    {
        return
        [
            new MonitorTarget
            {
                Index = 0,
                DeviceName = @"\\.\DISPLAY1",
                DisplayName = @"\\.\DISPLAY1",
                Bounds = new Rect(0, 0, 2560, 1440),
                WorkingArea = new Rect(0, 0, 2560, 1400),
                IsPrimary = true
            },
            new MonitorTarget
            {
                Index = 1,
                DeviceName = @"\\.\DISPLAY2",
                DisplayName = @"\\.\DISPLAY2",
                Bounds = new Rect(2560, 0, 1920, 1080),
                WorkingArea = new Rect(2560, 0, 1920, 1040),
                IsPrimary = false
            }
        ];
    }

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T typed)
            {
                yield return typed;
            }

            foreach (var descendant in FindVisualChildren<T>(child))
            {
                yield return descendant;
            }
        }
    }
}
