using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Caluna.Core.Models;
using Caluna.Core.Weather;
using Caluna.Desktop.Theming;
using Caluna.Desktop.ViewModels;
using Caluna.Desktop.Views;
using iNKORE.UI.WPF.ColorPicker;
using iNKORE.UI.WPF.Controls;
using iNKORE.UI.WPF.Modern.Controls;

namespace Caluna.Desktop.Services;

/// <summary>
/// 统一封装 ContentDialog 弹窗：城市搜索、强调色选择、确认框。
/// </summary>
public sealed class DialogService
{
    private readonly IWeatherService _weather;

    public DialogService(IWeatherService weather)
    {
        _weather = weather;
    }

    private static Window? Owner => Application.Current?.MainWindow;

    /// <summary>城市搜索弹窗；用户取消时返回 null。</summary>
    public async Task<CityCandidate?> PickCityAsync()
    {
        var viewModel = new CitySearchViewModel(_weather);
        var view = new CitySearchView { DataContext = viewModel };

        var dialog = new ContentDialog
        {
            Title = "选择城市",
            PrimaryButtonText = "切换到此城市",
            CloseButtonText = "取消",
            DefaultButton = ContentDialogButton.Primary,
            Content = view,
        };

        CityCandidate? chosen = null;
        void OnCandidateActivated(object? sender, CityCandidate candidate)
        {
            chosen = candidate;
            dialog.Hide();
        }

        viewModel.CandidateActivated += OnCandidateActivated;

        try
        {
            var result = Owner is null ? await dialog.ShowAsync() : await dialog.ShowAsync(Owner);
            if (result == ContentDialogResult.Primary)
            {
                chosen = viewModel.SelectedCandidate;
            }
        }
        finally
        {
            viewModel.CandidateActivated -= OnCandidateActivated;
            viewModel.Dispose();
        }

        return chosen;
    }

    /// <summary>强调色选择弹窗；返回 #RRGGBB，取消时返回 null。</summary>
    public async Task<string?> PickAccentColorAsync(string currentHex)
    {
        var picker = new PortableColorPicker
        {
            ShowAlpha = false,
            Width = 320,
            Height = 340,
            HorizontalAlignment = HorizontalAlignment.Center,
        };

        if (ThemeService.TryParseColor(currentHex, out var color))
        {
            picker.SelectedColor = color;
        }

        var panel = new SimpleStackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = 8,
            Children =
            {
                picker,
                new TextBlock
                {
                    Text = "拖动色相与饱和度选择颜色，右侧竖条可调整明暗。",
                    TextWrapping = TextWrapping.Wrap,
                    Opacity = 0.7,
                    HorizontalAlignment = HorizontalAlignment.Center,
                },
            },
        };

        var dialog = new ContentDialog
        {
            Title = "选择强调色",
            PrimaryButtonText = "应用",
            CloseButtonText = "取消",
            DefaultButton = ContentDialogButton.Primary,
            Content = panel,
        };

        var result = Owner is null ? await dialog.ShowAsync() : await dialog.ShowAsync(Owner);
        return result == ContentDialogResult.Primary ? ThemeService.ToHex(picker.SelectedColor) : null;
    }

    /// <summary>确认框。</summary>
    public async Task<bool> ConfirmAsync(string title, string message, string primaryText = "确定")
    {
        var dialog = new ContentDialog
        {
            Title = title,
            Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
            PrimaryButtonText = primaryText,
            CloseButtonText = "取消",
            DefaultButton = ContentDialogButton.Primary,
        };

        var result = Owner is null ? await dialog.ShowAsync() : await dialog.ShowAsync(Owner);
        return result == ContentDialogResult.Primary;
    }
}
