using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Caluna.Desktop.Controls;
using System.Windows.Threading;
using Caluna.Desktop.ViewModels;

namespace Caluna.Desktop.Views;

/// <summary>日历页：承载年 / 月 / 日视图、滚轮翻页与键盘导航。</summary>
public partial class CalendarPage : UserControl
{
    private readonly DispatcherTimer _wheelTimer = new() { Interval = TimeSpan.FromMilliseconds(180) };
    private int _wheelDelta;
    private DateTime _lastWheel = DateTime.MinValue;

    public CalendarPage(CalendarViewModel viewModel)
    {
        InitializeComponent();
        ViewModel = viewModel;
        DataContext = viewModel;
        _wheelTimer.Tick += (_, _) =>
        {
            _wheelTimer.Stop();
            _wheelDelta = 0;
        };
        Loaded += (_, _) =>
        {
            Focus();
            _viewsReady = true;
            SwitchView(ViewModel.ViewMode);
        };
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    public CalendarViewModel ViewModel { get; }

    private bool _viewsReady;
    private CalendarViewMode _activeMode = CalendarViewMode.Month;

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(CalendarViewModel.IsMonthView) or nameof(CalendarViewModel.IsYearView)
            or nameof(CalendarViewModel.IsDayView))
        {
            var mode = ViewModel.ViewMode;
            Dispatcher.BeginInvoke(new Action(() => SwitchView(mode)), DispatcherPriority.Loaded);
        }

        if (e.PropertyName is nameof(CalendarViewModel.IsDayView) or nameof(CalendarViewModel.SelectedDate))
        {
            Dispatcher.BeginInvoke(new Action(ScrollDayTimeline), DispatcherPriority.Background);
        }
    }

    private FrameworkElement? GetHost(CalendarViewMode mode) => mode switch
    {
        CalendarViewMode.Year => YearHost,
        CalendarViewMode.Day => DayHost,
        _ => MonthHost,
    };

    private static int Depth(CalendarViewMode mode) => mode switch
    {
        CalendarViewMode.Year => 1,
        CalendarViewMode.Day => 2,
        _ => 0,
    };

    /// <summary>切换月 / 年 / 日视图，并播放 DrillIn 页面过渡。</summary>
    private void SwitchView(CalendarViewMode mode)
    {
        var incoming = GetHost(mode);
        if (incoming is null)
        {
            return;
        }

        var outgoing = GetHost(_activeMode);
        if (!_viewsReady)
        {
            incoming.Visibility = Visibility.Visible;
            _activeMode = mode;
            UpdatePivotIndicator(animate: false);
            return;
        }

        if (mode == _activeMode && incoming.Visibility == Visibility.Visible)
        {
            UpdatePivotIndicator(animate: false);
            return;
        }

        var forward = Depth(mode) >= Depth(_activeMode);
        DrillIn.Play(incoming, ReferenceEquals(outgoing, incoming) ? null : outgoing, forward);
        _activeMode = mode;
        UpdatePivotIndicator(animate: true);
    }

    /// <summary>Pivot 指示条：跟随当前视图滑动，并同步文字强调。</summary>
    private void UpdatePivotIndicator(bool animate)
    {
        var active = ViewModel.IsMonthView ? PivotMonthButton
            : ViewModel.IsYearView ? PivotYearButton
            : PivotDayButton;

        foreach (var button in new[] { PivotMonthButton, PivotYearButton, PivotDayButton })
        {
            var isActive = ReferenceEquals(button, active);
            button.Foreground = (Brush)FindResource(isActive ? "Caluna.Brush.TextPrimary" : "Caluna.Brush.TextSecondary");
            button.FontWeight = isActive ? FontWeights.SemiBold : FontWeights.Normal;
        }

        if (active.ActualWidth <= 0)
        {
            return;
        }

        var x = active.TransformToAncestor(PivotStack).Transform(new Point(0, 0)).X + 12;
        var width = Math.Max(12, active.ActualWidth - 24);
        if (!animate)
        {
            PivotUnderline.Width = width;
            PivotUnderlineOffset.X = x;
            return;
        }

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var duration = TimeSpan.FromMilliseconds(240);
        PivotUnderline.BeginAnimation(FrameworkElement.WidthProperty,
            new DoubleAnimation(width, duration) { EasingFunction = ease });
        PivotUnderlineOffset.BeginAnimation(TranslateTransform.XProperty,
            new DoubleAnimation(x, duration) { EasingFunction = ease });
    }

    private void ScrollDayTimeline()
    {
        if (HourScroll is null)
        {
            return;
        }

        if (!ViewModel.IsDayView)
        {
            HourScroll.ScrollToTop();
            return;
        }

        var index = ViewModel.IsSelectedToday ? DateTime.Now.Hour : 0;
        HourScroll.ScrollToVerticalOffset(index * 34);
    }

    private void OnPageMouseWheel(object sender, MouseWheelEventArgs e)
    {
        // 只在日历内容区域响应滚轮，工具栏与按钮不参与周期切换。
        if (ToolbarHost.IsMouseOver)
        {
            return;
        }

        var now = DateTime.UtcNow;
        if ((now - _lastWheel).TotalMilliseconds > 220)
        {
            _wheelDelta = 0;
        }

        _lastWheel = now;
        _wheelDelta += e.Delta;
        if (Math.Abs(_wheelDelta) < 110)
        {
            _wheelTimer.Stop();
            _wheelTimer.Start();
            return;
        }

        var direction = _wheelDelta > 0 ? -1 : 1;
        _wheelDelta = 0;

        if (ViewModel.StepPage(direction))
        {
            e.Handled = true;
        }
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);

        if (Keyboard.Modifiers == ModifierKeys.Control)
        {
            switch (e.Key)
            {
                case Key.D1:
                case Key.NumPad1:
                    ViewModel.SetView(CalendarViewMode.Year);
                    e.Handled = true;
                    return;
                case Key.D2:
                case Key.NumPad2:
                    ViewModel.SetView(CalendarViewMode.Month);
                    e.Handled = true;
                    return;
                case Key.D3:
                case Key.NumPad3:
                    ViewModel.SetView(CalendarViewMode.Day);
                    Focus();
                    e.Handled = true;
                    return;
            }
        }

        switch (e.Key)
        {
            case Key.Escape:
                ViewModel.GoBack();
                e.Handled = true;
                break;
            case Key.Home:
            case Key.T:
                ViewModel.TodayCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.PageUp:
                if (ViewModel.PreviousCommand.CanExecute(null))
                {
                    ViewModel.PreviousCommand.Execute(null);
                    e.Handled = true;
                }

                break;
            case Key.PageDown:
                if (ViewModel.NextCommand.CanExecute(null))
                {
                    ViewModel.NextCommand.Execute(null);
                    e.Handled = true;
                }

                break;
            case Key.Left:
                ViewModel.MoveSelection(-1);
                e.Handled = true;
                break;
            case Key.Right:
                ViewModel.MoveSelection(1);
                e.Handled = true;
                break;
            case Key.Up when ViewModel.ViewMode == CalendarViewMode.Month:
                ViewModel.MoveSelection(-7);
                e.Handled = true;
                break;
            case Key.Down when ViewModel.ViewMode == CalendarViewMode.Month:
                ViewModel.MoveSelection(7);
                e.Handled = true;
                break;
        }
    }
}
