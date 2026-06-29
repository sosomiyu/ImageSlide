using System.Windows;
using ImageSlide.Models;

namespace ImageSlide;

public partial class MonitorSelectionWindow : Window
{
    private readonly List<MonitorTarget> _monitors;

    public MonitorSelectionResult? SelectionResult { get; private set; }

    public MonitorSelectionWindow(IReadOnlyList<MonitorTarget> monitors)
    {
        InitializeComponent();
        _monitors = monitors.ToList();
        MonitorList.ItemsSource = _monitors;
        MonitorList.SelectedIndex = 0;
        AllMonitorsRadio.IsChecked = _monitors.Count > 1;
        SingleMonitorRadio.IsChecked = _monitors.Count <= 1;
        MonitorList.IsEnabled = AllMonitorsRadio.IsChecked != true;
        UpdateHelpText();
    }

    private void SelectionMode_Changed(object sender, RoutedEventArgs e)
    {
        if (MonitorList is null)
        {
            return;
        }

        MonitorList.IsEnabled = SingleMonitorRadio.IsChecked == true;
        UpdateHelpText();
    }

    private void Start_Click(object sender, RoutedEventArgs e)
    {
        var useAll = AllMonitorsRadio.IsChecked == true;
        var targets = useAll
            ? _monitors
            : MonitorList.SelectedItem is MonitorTarget selected
                ? [selected]
                : [_monitors[0]];

        SelectionResult = new MonitorSelectionResult(targets, useAll);
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void UpdateHelpText()
    {
        SelectionHelpText.Text = AllMonitorsRadio.IsChecked == true
            ? "All monitors mode opens one slideshow window per monitor. Image lists are split per display to reduce duplicate images."
            : "Single monitor mode sizes the slideshow to the selected display resolution.";
    }
}

public sealed record MonitorSelectionResult(IReadOnlyList<MonitorTarget> Targets, bool UseAllMonitors);
