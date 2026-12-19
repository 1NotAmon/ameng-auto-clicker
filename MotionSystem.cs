using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Threading;

namespace AmonClicker;

internal static class MotionTiming
{
    public static readonly TimeSpan Hover = TimeSpan.FromMilliseconds(120);
    public static readonly TimeSpan ButtonPress = TimeSpan.FromMilliseconds(80);
    public static readonly TimeSpan Toggle = TimeSpan.FromMilliseconds(160);
    public static readonly TimeSpan Page = TimeSpan.FromMilliseconds(200);
    public static readonly TimeSpan Dialog = TimeSpan.FromMilliseconds(200);
    public static readonly TimeSpan Window = TimeSpan.FromMilliseconds(220);

    public static readonly IEasingFunction EaseOutCubic = Freeze(new CubicEase { EasingMode = EasingMode.EaseOut });
    public static readonly IEasingFunction EaseInOutCubic = Freeze(new CubicEase { EasingMode = EasingMode.EaseInOut });

    private static CubicEase Freeze(CubicEase easing)
    {
        easing.Freeze();
        return easing;
    }
}

internal static class MotionSettings
{
    private const uint SpiGetClientAreaAnimation = 0x1042;
    public const int WmSettingChange = 0x001A;
    private static bool _userEnabled = true;
    private static bool _systemEnabled = ReadSystemSetting();

    public static bool IsEnabled => _userEnabled && _systemEnabled;

    public static void SetUserEnabled(bool enabled) => _userEnabled = enabled;

    public static void RefreshSystemPolicy()
    {
        _systemEnabled = ReadSystemSetting();
    }

    private static bool ReadSystemSetting()
    {
        var enabled = 1;
        try
        {
            return !SystemParametersInfo(SpiGetClientAreaAnimation, 0, ref enabled, 0) || enabled != 0;
        }
        catch (DllNotFoundException)
        {
            return true;
        }
        catch (EntryPointNotFoundException)
        {
            return true;
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint parameter, ref int value, uint flags);
}

internal static class MotionWindow
{
    private sealed class State
    {
        public TimeSpan Duration { get; set; }
        public bool AllowClose { get; set; }
        public bool Closing { get; set; }
        public bool Attached { get; set; }
    }

    private static readonly ConditionalWeakTable<Window, State> States = new();

    public static void Attach(Window window, TimeSpan? duration = null)
    {
        var state = States.GetValue(window, _ => new State());
        if (state.Attached) return;
        state.Attached = true;
        state.Duration = duration ?? MotionTiming.Window;
        window.Loaded += (_, _) => AnimateOpen(window, state.Duration);
        window.Closing += (_, e) => AnimateClose(window, state, e);
    }

    private static void AnimateOpen(Window window, TimeSpan duration)
    {
        if (!MotionSettings.IsEnabled)
        {
            window.Opacity = 1;
            window.RenderTransform = Transform.Identity;
            return;
        }

        window.Opacity = 0;
        window.RenderTransform = Transform.Identity;
        window.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, new Duration(duration))
        {
            EasingFunction = MotionTiming.EaseOutCubic
        });
    }

    private static void AnimateClose(Window window, State state, System.ComponentModel.CancelEventArgs e)
    {
        if (state.AllowClose)
        {
            state.AllowClose = false;
            return;
        }
        if (state.Closing) { e.Cancel = true; return; }
        if (!MotionSettings.IsEnabled)
        {
            e.Cancel = false;
            return;
        }

        e.Cancel = true;
        state.Closing = true;
        var duration = state.Duration;
        var fromOpacity = window.Opacity;
        var fade = new DoubleAnimation(fromOpacity, 0, new Duration(duration))
        {
            EasingFunction = MotionTiming.EaseInOutCubic
        };
        fade.Completed += (_, _) =>
        {
            state.AllowClose = true;
            state.Closing = false;
            window.Close();
        };
        window.BeginAnimation(UIElement.OpacityProperty, fade, HandoffBehavior.SnapshotAndReplace);
    }
}

public enum MotionRole
{
    None,
    Button,
    Navigation,
    Card,
    Toggle,
    Tooltip
}

public static class MotionBehavior
{
    public static readonly DependencyProperty RoleProperty = DependencyProperty.RegisterAttached(
        "Role", typeof(MotionRole), typeof(MotionBehavior), new PropertyMetadata(MotionRole.None, OnRoleChanged));

    public static MotionRole GetRole(DependencyObject target) => (MotionRole)target.GetValue(RoleProperty);
    public static void SetRole(DependencyObject target, MotionRole value) => target.SetValue(RoleProperty, value);

    private static readonly ConditionalWeakTable<DependencyObject, Attachment> Attachments = new();

    private sealed class Attachment
    {
        public bool Wired { get; set; }
    }

    private static void OnRoleChanged(DependencyObject target, DependencyPropertyChangedEventArgs e)
    {
        if (target is not FrameworkElement element || (MotionRole)e.NewValue == MotionRole.None) return;
        var attachment = Attachments.GetValue(target, _ => new Attachment());
        if (attachment.Wired) return;
        attachment.Wired = true;

        switch (element)
        {
            case Button button:
                AttachButton(button);
                break;
            case CheckBox checkBox:
                AttachToggle(checkBox);
                break;
            case Border border:
                AttachCard(border);
                break;
            case ToolTip toolTip:
                AttachTooltip(toolTip);
                break;
        }
    }

    private static void AttachButton(Button button)
    {
        button.Loaded += (_, _) => PrepareButton(button);
        button.MouseEnter += (_, _) => AnimateButton(button, MotionSettings.IsEnabled ? 1.012 : 1, MotionTiming.Hover);
        button.MouseLeave += (_, _) => AnimateButton(button, 1, MotionTiming.Hover);
        button.PreviewMouseLeftButtonDown += (_, _) => AnimateButton(button, 0.978, MotionTiming.ButtonPress);
        button.PreviewMouseLeftButtonUp += (_, _) => AnimateButton(button, button.IsMouseOver ? 1.012 : 1, MotionTiming.ButtonPress);
        button.LostMouseCapture += (_, _) => AnimateButton(button, button.IsMouseOver ? 1.012 : 1, MotionTiming.ButtonPress);
        DependencyPropertyDescriptor.FromProperty(FrameworkElement.TagProperty, typeof(Button))?.AddValueChanged(button, (_, _) => UpdateNavigation(button, animate: true));
    }

    private static void PrepareButton(Button button)
    {
        button.ApplyTemplate();
        if (GetRole(button) == MotionRole.Navigation) UpdateNavigation(button, animate: false);
    }

    private static void AnimateButton(Button button, double scale, TimeSpan duration)
    {
        if (!button.IsLoaded) return;
        if (!MotionSettings.IsEnabled) scale = 1;
        button.ApplyTemplate();
        if (button.Template.FindName("Chrome", button) is not FrameworkElement chrome) return;
        AnimateScale(chrome, scale, duration, MotionTiming.EaseOutCubic);
    }

    private static void UpdateNavigation(Button button, bool animate)
    {
        if (!button.IsLoaded || GetRole(button) != MotionRole.Navigation) return;
        button.ApplyTemplate();
        if (button.Template.FindName("SelectedMark", button) is not FrameworkElement marker) return;
        var selected = string.Equals(button.Tag?.ToString(), "Selected", StringComparison.Ordinal);
        marker.Visibility = Visibility.Visible;
        var transform = marker.RenderTransform as ScaleTransform;
        if (transform is null || transform.IsFrozen)
        {
            transform = transform?.CloneCurrentValue() ?? new ScaleTransform(1, selected ? 1 : 0.82);
            marker.RenderTransform = transform;
        }

        if (!animate || !MotionSettings.IsEnabled)
        {
            marker.BeginAnimation(UIElement.OpacityProperty, null);
            transform.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            marker.Opacity = selected ? 1 : 0;
            transform.ScaleY = selected ? 1 : 0.82;
            return;
        }

        marker.BeginAnimation(UIElement.OpacityProperty, null);
        transform.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        if (selected)
        {
            marker.Opacity = 0;
            transform.ScaleY = 0.82;
            AnimateDouble(marker, UIElement.OpacityProperty, 1, MotionTiming.Hover, MotionTiming.EaseOutCubic);
            AnimateDouble(transform, ScaleTransform.ScaleYProperty, 1, MotionTiming.Hover, MotionTiming.EaseOutCubic);
        }
        else
        {
            AnimateDouble(marker, UIElement.OpacityProperty, 0, MotionTiming.Hover, MotionTiming.EaseOutCubic);
            AnimateDouble(transform, ScaleTransform.ScaleYProperty, 0.82, MotionTiming.Hover, MotionTiming.EaseOutCubic);
        }
    }

    private static void AttachCard(Border border)
    {
        border.Loaded += (_, _) => EnsureScaleTransform(border);
        border.MouseEnter += (_, _) => AnimateScale(border, MotionSettings.IsEnabled ? 1.004 : 1, MotionTiming.Hover, MotionTiming.EaseOutCubic);
        border.MouseLeave += (_, _) => AnimateScale(border, 1, MotionTiming.Hover, MotionTiming.EaseOutCubic);
    }

    private static void AttachToggle(CheckBox toggle)
    {
        toggle.Loaded += (_, _) => UpdateToggle(toggle, animate: false);
        toggle.Checked += (_, _) => UpdateToggle(toggle, animate: true);
        toggle.Unchecked += (_, _) => UpdateToggle(toggle, animate: true);
    }

    public static void RefreshToggle(CheckBox toggle) => UpdateToggle(toggle, animate: false);

    public static void TransitionToggle(CheckBox toggle, bool fromChecked)
    {
        if (!toggle.IsLoaded || !MotionSettings.IsEnabled)
        {
            UpdateToggle(toggle, animate: false);
            return;
        }
        toggle.ApplyTemplate();
        if (toggle.Template.FindName("Track", toggle) is not Border track ||
            toggle.Template.FindName("Thumb", toggle) is not FrameworkElement thumb) return;
        if (thumb.RenderTransform is not TranslateTransform offset)
        {
            offset = new TranslateTransform();
            thumb.RenderTransform = offset;
        }
        offset.BeginAnimation(TranslateTransform.XProperty, null);
        offset.X = fromChecked ? 18 : 0;
        var fromBrush = fromChecked
            ? Application.Current.Resources["AccentBrush"] as SolidColorBrush
            : Application.Current.Resources["SurfaceTertiaryBrush"] as SolidColorBrush;
        track.Background = new SolidColorBrush(fromBrush?.Color ?? Colors.Gray);
        UpdateToggle(toggle, animate: true);
    }

    private static void UpdateToggle(CheckBox toggle, bool animate)
    {
        if (!toggle.IsLoaded) return;
        toggle.ApplyTemplate();
        if (toggle.Template.FindName("Track", toggle) is not Border track ||
            toggle.Template.FindName("Thumb", toggle) is not FrameworkElement thumb) return;

        if (thumb.RenderTransform is not TranslateTransform offset)
        {
            offset = new TranslateTransform();
            thumb.RenderTransform = offset;
        }
        var isChecked = toggle.IsChecked == true;
        var travel = isChecked ? 18d : 0d;
        var accent = Application.Current.Resources["AccentBrush"] as SolidColorBrush;
        var neutral = Application.Current.Resources["SurfaceTertiaryBrush"] as SolidColorBrush;
        var color = isChecked ? accent?.Color ?? Colors.DodgerBlue : neutral?.Color ?? Colors.Gray;

        if (!animate || !MotionSettings.IsEnabled)
        {
            offset.BeginAnimation(TranslateTransform.XProperty, null);
            offset.X = travel;
            track.Background = new SolidColorBrush(color);
            return;
        }

        AnimateDouble(offset, TranslateTransform.XProperty, travel, MotionTiming.Toggle, MotionTiming.EaseInOutCubic);
        var current = track.Background as SolidColorBrush;
        var brush = current?.CloneCurrentValue() ?? new SolidColorBrush(color);
        track.Background = brush;
        brush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(color, new Duration(MotionTiming.Toggle))
        {
            EasingFunction = MotionTiming.EaseInOutCubic
        }, HandoffBehavior.SnapshotAndReplace);
    }

    private static void AttachTooltip(ToolTip toolTip)
    {
        toolTip.Opened += (_, _) =>
        {
            if (!MotionSettings.IsEnabled)
            {
                toolTip.BeginAnimation(UIElement.OpacityProperty, null);
                toolTip.Opacity = 1;
                return;
            }
            toolTip.Opacity = 0;
            AnimateDouble(toolTip, UIElement.OpacityProperty, 1, MotionTiming.Hover, MotionTiming.EaseOutCubic);
        };
        toolTip.Closed += (_, _) =>
        {
            toolTip.BeginAnimation(UIElement.OpacityProperty, null);
            toolTip.Opacity = 1;
        };
    }

    public static void TransitionPage(FrameworkElement? oldPage, FrameworkElement newPage)
    {
        if (ReferenceEquals(oldPage, newPage)) return;
        StopElementAnimation(newPage);
        newPage.Visibility = Visibility.Visible;
        newPage.IsHitTestVisible = true;

        if (oldPage is not null)
        {
            StopElementAnimation(oldPage);
            oldPage.IsHitTestVisible = false;
        }

        if (!MotionSettings.IsEnabled)
        {
            if (oldPage is not null)
            {
                oldPage.Visibility = Visibility.Collapsed;
                oldPage.IsHitTestVisible = true;
            }
            newPage.Opacity = 1;
            newPage.RenderTransform = Transform.Identity;
            return;
        }

        newPage.Opacity = 0;
        var incoming = new TranslateTransform(0, 8);
        newPage.RenderTransform = incoming;
        var storyboard = new Storyboard();
        AddStoryboardAnimation(storyboard, newPage, UIElement.OpacityProperty, 1, MotionTiming.Page, MotionTiming.EaseOutCubic);
        AddStoryboardAnimation(storyboard, incoming, TranslateTransform.YProperty, 0, MotionTiming.Page, MotionTiming.EaseOutCubic);
        if (oldPage is not null)
        {
            var outgoing = new TranslateTransform(0, 0);
            oldPage.RenderTransform = outgoing;
            AddStoryboardAnimation(storyboard, oldPage, UIElement.OpacityProperty, 0, MotionTiming.Page, MotionTiming.EaseInOutCubic);
            AddStoryboardAnimation(storyboard, outgoing, TranslateTransform.YProperty, -4, MotionTiming.Page, MotionTiming.EaseInOutCubic);
        }
        storyboard.Completed += (_, _) =>
        {
            if (oldPage is not null)
            {
                oldPage.Visibility = Visibility.Collapsed;
                oldPage.IsHitTestVisible = true;
                oldPage.Opacity = 1;
                oldPage.RenderTransform = Transform.Identity;
            }
            newPage.Opacity = 1;
            newPage.RenderTransform = Transform.Identity;
        };
        storyboard.Begin(newPage, HandoffBehavior.SnapshotAndReplace, isControllable: true);
    }

    public static void TransitionStatus(TextBlock label, TextBlock description, Ellipse indicator, string labelText, string descriptionText, Brush targetBrush)
    {
        var textChanged = !string.Equals(label.Text, labelText, StringComparison.Ordinal) ||
                          !string.Equals(description.Text, descriptionText, StringComparison.Ordinal);
        if (textChanged)
        {
            label.BeginAnimation(UIElement.OpacityProperty, null);
            description.BeginAnimation(UIElement.OpacityProperty, null);
            label.Text = labelText;
            description.Text = descriptionText;
            if (MotionSettings.IsEnabled)
            {
                label.Opacity = 0.62;
                description.Opacity = 0.72;
                AnimateDouble(label, UIElement.OpacityProperty, 1, MotionTiming.Hover, MotionTiming.EaseOutCubic);
                AnimateDouble(description, UIElement.OpacityProperty, 1, MotionTiming.Hover, MotionTiming.EaseOutCubic);
            }
            else
            {
                label.Opacity = 1;
                description.Opacity = 1;
            }
        }

        if (targetBrush is not SolidColorBrush target) return;
        var current = indicator.Fill as SolidColorBrush;
        if (current?.Color == target.Color) return;
        var currentColor = current?.Color ?? target.Color;
        var mutable = new SolidColorBrush(currentColor);
        indicator.Fill = mutable;
        if (!MotionSettings.IsEnabled)
        {
            mutable.Color = target.Color;
            return;
        }
        mutable.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(target.Color, new Duration(MotionTiming.Hover))
        {
            EasingFunction = MotionTiming.EaseOutCubic
        }, HandoffBehavior.SnapshotAndReplace);
        var scale = EnsureScaleTransform(indicator);
        scale.ScaleX = 0.78;
        scale.ScaleY = 0.78;
        AnimateScale(indicator, 1, MotionTiming.Hover, MotionTiming.EaseOutCubic);
    }

    private static void StopElementAnimation(FrameworkElement element)
    {
        element.BeginAnimation(UIElement.OpacityProperty, null);
        element.Opacity = 1;
        if (element.RenderTransform is TranslateTransform translate)
        {
            translate.BeginAnimation(TranslateTransform.YProperty, null);
            element.RenderTransform = Transform.Identity;
        }
    }

    private static ScaleTransform EnsureScaleTransform(FrameworkElement element)
    {
        if (element.RenderTransform is ScaleTransform existing && !existing.IsFrozen) return existing;
        var scale = element.RenderTransform is ScaleTransform frozen
            ? frozen.CloneCurrentValue()
            : new ScaleTransform(1, 1);
        element.RenderTransformOrigin = new Point(0.5, 0.5);
        element.RenderTransform = scale;
        return scale;
    }

    private static void AnimateScale(FrameworkElement element, double value, TimeSpan duration, IEasingFunction easing)
    {
        if (!MotionSettings.IsEnabled) value = 1;
        var scale = EnsureScaleTransform(element);
        AnimateDouble(scale, ScaleTransform.ScaleXProperty, value, duration, easing);
        AnimateDouble(scale, ScaleTransform.ScaleYProperty, value, duration, easing);
    }

    private static void AnimateDouble(DependencyObject target, DependencyProperty property, double value, TimeSpan duration, IEasingFunction easing)
    {
        if (!MotionSettings.IsEnabled)
        {
            if (target is Animatable animatable) animatable.BeginAnimation(property, null);
            target.SetValue(property, value);
            return;
        }
        var animation = new DoubleAnimation(value, new Duration(duration)) { EasingFunction = easing };
        if (target is Animatable targetAnimatable)
            targetAnimatable.BeginAnimation(property, animation, HandoffBehavior.SnapshotAndReplace);
        else if (target is UIElement element)
            element.BeginAnimation(property, animation, HandoffBehavior.SnapshotAndReplace);
    }

    private static void AddStoryboardAnimation(Storyboard storyboard, DependencyObject target, DependencyProperty property, double to, TimeSpan duration, IEasingFunction easing)
    {
        var animation = new DoubleAnimation(to, new Duration(duration)) { EasingFunction = easing };
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, new PropertyPath(property));
        storyboard.Children.Add(animation);
    }
}
