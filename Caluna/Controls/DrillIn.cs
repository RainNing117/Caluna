using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Caluna.Desktop.Controls;

/// <summary>
/// WinUI Page Transitions 中 DrillIn 的 WPF 实现：进入视图自下而上滑入并淡入，
/// 返回时改为自上而下，动画曲线与时长参考 Fluent Motion（300ms / 减速曲线）。
/// </summary>
public static class DrillIn
{
    private static readonly Duration EnterDuration = TimeSpan.FromMilliseconds(320);
    private static readonly Duration LeaveDuration = TimeSpan.FromMilliseconds(140);
    private const double Travel = 44;

    public static void Play(FrameworkElement? incoming, FrameworkElement? outgoing, bool forward)
    {
        if (incoming is null)
        {
            return;
        }

        var direction = forward ? 1d : -1d;
        var translate = new TranslateTransform(0, Travel * direction);
        incoming.RenderTransform = translate;
        incoming.Opacity = 0;
        incoming.Visibility = Visibility.Visible;

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var fade = new DoubleAnimation(1, EnterDuration) { EasingFunction = ease };
        fade.Completed += (_, _) =>
        {
            incoming.BeginAnimation(UIElement.OpacityProperty, null);
            incoming.Opacity = 1;
            translate.BeginAnimation(TranslateTransform.YProperty, null);
            translate.Y = 0;
        };
        incoming.BeginAnimation(UIElement.OpacityProperty, fade);
        translate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, EnterDuration) { EasingFunction = ease });

        if (outgoing is null || ReferenceEquals(incoming, outgoing))
        {
            return;
        }

        // 退出的视图短暂下沉并淡出，避免与进入视图硬切。
        var leaveTranslate = new TranslateTransform(0, 0);
        outgoing.RenderTransform = leaveTranslate;
        var leaveEase = new CubicEase { EasingMode = EasingMode.EaseIn };
        var leaveFade = new DoubleAnimation(0, LeaveDuration) { EasingFunction = leaveEase };
        leaveFade.Completed += (_, _) =>
        {
            outgoing.BeginAnimation(UIElement.OpacityProperty, null);
            outgoing.Opacity = 1;
            leaveTranslate.BeginAnimation(TranslateTransform.YProperty, null);
            leaveTranslate.Y = 0;
            outgoing.Visibility = Visibility.Collapsed;
        };
        outgoing.BeginAnimation(UIElement.OpacityProperty, leaveFade);
        leaveTranslate.BeginAnimation(
            TranslateTransform.YProperty,
            new DoubleAnimation(-Travel * 0.28 * direction, LeaveDuration) { EasingFunction = leaveEase });
    }
}
