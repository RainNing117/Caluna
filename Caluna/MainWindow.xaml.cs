using System.ComponentModel;
using System.Windows;
using System.Windows.Threading;
using Caluna.Desktop.Controls;
using Caluna.Desktop.ViewModels;
using Caluna.Desktop.Views;
using iNKORE.UI.WPF.Modern.Controls;

namespace Caluna.Desktop;

/// <summary>主窗口：左侧导航 + 常驻页面（保留各页状态，切换时播放 DrillIn 过渡）。</summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel viewModel;
    private readonly Dictionary<string, FrameworkElement> pages = new(StringComparer.Ordinal);
    private FrameworkElement? activePage;

    public MainWindow(MainViewModel viewModel)
    {
        this.viewModel = viewModel;
        InitializeComponent();
        DataContext = viewModel;

        AddPage("calendar", new CalendarPage(viewModel.Calendar));
        AddPage("weather", new WeatherPage(viewModel.Weather));
        AddPage("settings", new SettingsPage(viewModel.Settings));

        Loaded += OnLoaded;
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void AddPage(string key, FrameworkElement page)
    {
        page.Visibility = Visibility.Collapsed;
        pages[key] = page;
        PageHost.Children.Add(page);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Navigation.SelectedItem = CalendarItem;
        ShowPage("calendar", animate: false);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.IsCalendarActive) or nameof(MainViewModel.IsWeatherActive)
            or nameof(MainViewModel.IsSettingsActive))
        {
            var key = viewModel.IsWeatherActive ? "weather" : viewModel.IsSettingsActive ? "settings" : "calendar";
            Dispatcher.BeginInvoke(new Action(() => ShowPage(key, animate: true)), DispatcherPriority.Loaded);
        }
    }

    private void OnNavigationSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is not NavigationViewItem item || item.Tag is not string tag)
        {
            return;
        }

        viewModel.Navigate(tag);
    }

    private void ShowPage(string key, bool animate)
    {
        if (!pages.TryGetValue(key, out var target))
        {
            return;
        }

        if (ReferenceEquals(target, activePage) && target.Visibility == Visibility.Visible)
        {
            return;
        }

        var outgoing = activePage;
        if (activePage is not null && !ReferenceEquals(activePage, target))
        {
            activePage.Visibility = Visibility.Collapsed;
        }

        activePage = target;
        if (!animate)
        {
            target.Visibility = Visibility.Visible;
            return;
        }

        DrillIn.Play(target, null, forward: true);
    }
}
