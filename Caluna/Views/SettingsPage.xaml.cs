using System.Windows.Controls;
using Caluna.Desktop.ViewModels;

namespace Caluna.Desktop.Views;

/// <summary>设置页：外观、日历、天气与关于。</summary>
public partial class SettingsPage : UserControl
{
    public SettingsPage(SettingsViewModel viewModel)
    {
        InitializeComponent();
        ViewModel = viewModel;
        DataContext = viewModel;
    }

    public SettingsViewModel ViewModel { get; }
    private void OnAccentMenuClick(object sender, System.Windows.RoutedEventArgs e)
    {
        if (sender is iNKORE.UI.WPF.Modern.Controls.DropDownButton button && button.Flyout is { } flyout)
        {
            flyout.ShowAt(button);
        }
    }
    private void OnFollowSystemToggled(object sender, System.Windows.RoutedEventArgs e)
    {
        if (sender is not iNKORE.UI.WPF.Modern.Controls.ToggleSwitch toggle || toggle.IsOn == ViewModel.IsThemeSystem)
        {
            return;
        }

        ViewModel.SetThemeCommand.Execute(toggle.IsOn ? "System" : "Light");
    }

    private void OnThemeRadioClick(object sender, System.Windows.RoutedEventArgs e)
    {
        if (sender is System.Windows.FrameworkElement { Tag: string mode } &&
            DataContext is Caluna.Desktop.ViewModels.SettingsViewModel viewModel)
        {
            viewModel.SetTheme(mode);
        }
    }
}
