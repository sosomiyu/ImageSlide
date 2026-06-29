using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using ImageSlide.Models;

namespace ImageSlide;

public partial class MonitorSelectionWindow : Window
{
    private readonly List<SelectableMonitorTarget> _monitors;

    public MonitorSelectionResult? SelectionResult { get; private set; }

    public MonitorSelectionWindow(IReadOnlyList<MonitorTarget> monitors)
    {
        InitializeComponent();
        _monitors = monitors
            .Select((monitor, index) => new SelectableMonitorTarget(monitor)
            {
                IsSelected = index == 0
            })
            .ToList();

        MonitorList.ItemsSource = _monitors;
        UpdateHelpText();
    }

    private void Start_Click(object sender, RoutedEventArgs e)
    {
        var selected = _monitors
            .Where(monitor => monitor.IsSelected)
            .Select(monitor => monitor.Target)
            .ToList();

        if (selected.Count == 0)
        {
            SelectionHelpText.Text = "Select at least one monitor.";
            return;
        }

        SelectionResult = new MonitorSelectionResult(selected, selected.Count > 1);
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void UpdateHelpText()
    {
        SelectionHelpText.Text = "One checked monitor starts one slideshow. Multiple checked monitors start one slideshow per monitor and split images to reduce duplicates.";
    }
}

public sealed record MonitorSelectionResult(IReadOnlyList<MonitorTarget> Targets, bool UseAllMonitors);

public sealed class SelectableMonitorTarget : INotifyPropertyChanged
{
    private bool _isSelected;

    public SelectableMonitorTarget(MonitorTarget target)
    {
        Target = target;
    }

    public MonitorTarget Target { get; }
    public string Description => Target.Description;

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
            {
                return;
            }

            _isSelected = value;
            OnPropertyChanged();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
