using System.Windows.Controls;
using System.Windows.Input;
using Caluna.Core.Models;
using Caluna.Desktop.ViewModels;

namespace Caluna.Desktop.Views;

/// <summary>城市搜索视图，作为 ContentDialog 内容使用。</summary>
public partial class CitySearchView : UserControl
{
    public CitySearchView()
    {
        InitializeComponent();
        Loaded += (_, _) => QueryBox.Focus();
    }

    private CitySearchViewModel ViewModel => (CitySearchViewModel)DataContext;

    private void OnQueryKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            if (ViewModel.SearchCommand.CanExecute(null))
            {
                ViewModel.SearchCommand.Execute(null);
            }

            e.Handled = true;
        }
    }

    private void OnResultDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ResultList.SelectedItem is CityCandidate candidate)
        {
            ViewModel.Activate(candidate);
        }
    }
}
