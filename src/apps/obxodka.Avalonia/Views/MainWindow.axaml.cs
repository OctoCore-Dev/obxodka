using obxodka.Avalonia.ViewModels;

namespace obxodka.Avalonia.Views;

public sealed partial class MainWindow : Window
{
    private const double BottomNavBreakpoint = 680;
    private const double CollapsedSidebarBreakpoint = 980;

    private bool? _isBottomNavMode;
    private bool? _isNarrowSidebarMode;

    public MainWindow()
    {
        InitializeComponent();
        SizeChanged += OnWindowSizeChanged;
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        ApplyResponsiveChrome(Bounds.Width);
    }

    private void OnWindowSizeChanged(object? sender, SizeChangedEventArgs e) =>
        ApplyResponsiveChrome(e.NewSize.Width);

    private void ApplyResponsiveChrome(double width)
    {
        if (width <= 0)
        {
            return;
        }

        var useBottomNav = width < BottomNavBreakpoint;
        if (_isBottomNavMode != useBottomNav)
        {
            _isBottomNavMode = useBottomNav;
            SidebarBorder.IsVisible = !useBottomNav;
            BottomNavBorder.IsVisible = useBottomNav;
            BannerBorder.Margin = useBottomNav
                ? new Thickness(12, 12, 12, 0)
                : new Thickness(28, 16, 28, 0);
        }

        var useCollapsedSidebar = width < CollapsedSidebarBreakpoint;
        if (!useBottomNav && _isNarrowSidebarMode != useCollapsedSidebar)
        {
            _isNarrowSidebarMode = useCollapsedSidebar;
            if (DataContext is MainViewModel vm)
            {
                vm.IsSidebarExpanded = !useCollapsedSidebar;
            }
        }
    }
}
