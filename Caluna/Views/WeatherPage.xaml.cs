using System.Windows.Controls;
using Caluna.Desktop.ViewModels;

namespace Caluna.Desktop.Views;

/// <summary>天气页：当前天气、逐小时与未来七天。</summary>
public partial class WeatherPage : UserControl
{
    public WeatherPage(WeatherViewModel viewModel)
    {
        InitializeComponent();
        ViewModel = viewModel;
        DataContext = viewModel;
    }

    public WeatherViewModel ViewModel { get; }
}
