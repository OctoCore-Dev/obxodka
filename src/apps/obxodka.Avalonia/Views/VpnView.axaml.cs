using Avalonia.Controls.Primitives;
using obxodka.Avalonia.ViewModels;

namespace obxodka.Avalonia.Views;

public sealed partial class VpnView : UserControl
{
    private const double TwoColumnBreakpoint = 740;
    private const double ShortWindowBreakpoint = 540;
    private const double SingleStatBreakpoint = 420;

    private MainViewModel? _vm;
    private bool? _isStacked;
    private bool? _isSingleStatColumn;

    public VpnView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        SizeChanged += OnViewSizeChanged;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        _vm?.TrafficSampleReceived -= OnTrafficSample;
        _vm = DataContext as MainViewModel;
        _vm?.TrafficSampleReceived += OnTrafficSample;
    }

    private void OnViewSizeChanged(object? sender, SizeChangedEventArgs e) =>
        ApplyAdaptiveLayout(e.NewSize.Width, e.NewSize.Height);

    private void ApplyAdaptiveLayout(double width, double height)
    {
        if (width <= 0 || height <= 0)
        {
            return;
        }

        var stacked = width < TwoColumnBreakpoint;
        var isShort = height < ShortWindowBreakpoint;
        var singleStat = width < SingleStatBreakpoint;

        if (_isStacked != stacked)
        {
            _isStacked = stacked;
            if (stacked)
            {
                MainGrid.Margin = new Thickness(12, 12);
                MainGrid.ColumnDefinitions = ColumnDefinitions.Parse("*");
                MainGrid.RowDefinitions = RowDefinitions.Parse("Auto,Auto");
                Grid.SetRow(LeftCard, 0);
                Grid.SetColumn(LeftCard, 0);
                Grid.SetRow(RightPanel, 1);
                Grid.SetColumn(RightPanel, 0);
                RightPanel.RowDefinitions = RowDefinitions.Parse("Auto,Auto,Auto");
            }
            else
            {
                MainGrid.Margin = new Thickness(28, 24);
                MainGrid.ColumnDefinitions = ColumnDefinitions.Parse("*,*");
                MainGrid.RowDefinitions = RowDefinitions.Parse("*");
                Grid.SetRow(LeftCard, 0);
                Grid.SetColumn(LeftCard, 0);
                Grid.SetRow(RightPanel, 0);
                Grid.SetColumn(RightPanel, 1);
                RightPanel.RowDefinitions = RowDefinitions.Parse("Auto,2*,*");
            }
        }

        var scrollVisibility = stacked || isShort
            ? ScrollBarVisibility.Auto
            : ScrollBarVisibility.Disabled;
        if (VpnScroll.VerticalScrollBarVisibility != scrollVisibility)
        {
            VpnScroll.VerticalScrollBarVisibility = scrollVisibility;
        }

        if (_isSingleStatColumn != singleStat)
        {
            _isSingleStatColumn = singleStat;
            if (singleStat)
            {
                StatsGrid.ColumnDefinitions = ColumnDefinitions.Parse("*");
                StatsGrid.RowDefinitions = RowDefinitions.Parse("Auto,Auto");
                Grid.SetRow(TimeCard, 0);
                Grid.SetColumn(TimeCard, 0);
                Grid.SetRow(TrafficTotalCard, 1);
                Grid.SetColumn(TrafficTotalCard, 0);
            }
            else
            {
                StatsGrid.ColumnDefinitions = ColumnDefinitions.Parse("*,*");
                StatsGrid.RowDefinitions = RowDefinitions.Parse("*");
                Grid.SetRow(TimeCard, 0);
                Grid.SetColumn(TimeCard, 0);
                Grid.SetRow(TrafficTotalCard, 0);
                Grid.SetColumn(TrafficTotalCard, 1);
            }
        }
    }

    private void OnTrafficSample(long dl, long ul) => TrafficGraph.PushSample(dl, ul);
}
