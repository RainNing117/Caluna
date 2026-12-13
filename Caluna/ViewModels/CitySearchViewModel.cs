using System.Collections.ObjectModel;
using System.Windows.Threading;
using Caluna.Core.Models;
using Caluna.Core.Weather;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Caluna.Desktop.ViewModels;

/// <summary>城市搜索弹窗的视图模型。</summary>
public sealed partial class CitySearchViewModel : ObservableObject, IDisposable
{
    private readonly IWeatherService _weather;
    private readonly DispatcherTimer _debounceTimer = new() { Interval = TimeSpan.FromMilliseconds(350) };
    private CancellationTokenSource? _searchCts;

    public CitySearchViewModel(IWeatherService weather)
    {
        _weather = weather;
        SearchCommand = new AsyncRelayCommand(SearchAsync);
        _debounceTimer.Tick += async (_, _) =>
        {
            _debounceTimer.Stop();
            await SearchAsync();
        };
    }

    public ObservableCollection<CityCandidate> Results { get; } = new();

    public IAsyncRelayCommand SearchCommand { get; }

    [ObservableProperty]
    private string query = string.Empty;

    [ObservableProperty]
    private bool isSearching;

    [ObservableProperty]
    private string statusText = "输入城市名称后按回车搜索，例如“上海”“杭州”“成都”。";

    [ObservableProperty]
    private bool isStatusError;

    [ObservableProperty]
    private CityCandidate? selectedCandidate;

    [ObservableProperty]
    private bool hasResults;

    /// <summary>用户双击某条结果时触发，宿主可据此关闭对话框。</summary>
    public event EventHandler<CityCandidate>? CandidateActivated;

    public void Activate(CityCandidate candidate)
    {
        SelectedCandidate = candidate;
        CandidateActivated?.Invoke(this, candidate);
    }

    private async Task SearchAsync()
    {
        _debounceTimer.Stop();
        var text = Query.Trim();
        if (text.Length == 0)
        {
            Results.Clear();
            HasResults = false;
            StatusText = "输入城市名称后按回车搜索，例如“上海”“杭州”“成都”。";
            IsStatusError = false;
            return;
        }

        _searchCts?.Cancel();
        _searchCts?.Dispose();
        _searchCts = new CancellationTokenSource();
        var token = _searchCts.Token;

        IsSearching = true;
        StatusText = "正在搜索…";
        IsStatusError = false;

        try
        {
            var results = await _weather.SearchCitiesAsync(text, token);
            if (token.IsCancellationRequested)
            {
                return;
            }

            Results.Clear();
            foreach (var candidate in results)
            {
                Results.Add(candidate);
            }

            HasResults = Results.Count > 0;
            SelectedCandidate = Results.FirstOrDefault();
            StatusText = HasResults
                ? $"找到 {Results.Count} 个结果，双击可直接切换。"
                : $"没有找到“{text}”相关的城市，请尝试省 + 市，例如“广东 深圳”。";
            IsStatusError = !HasResults;
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            HasResults = false;
            StatusText = $"搜索失败：{ex.Message}";
            IsStatusError = true;
        }
        finally
        {
            if (!token.IsCancellationRequested)
            {
                IsSearching = false;
            }
        }
    }

    partial void OnQueryChanged(string value)
    {
        _debounceTimer.Stop();
        _debounceTimer.Start();
    }

    public void Dispose()
    {
        _debounceTimer.Stop();
        _searchCts?.Cancel();
        _searchCts?.Dispose();
    }
}
