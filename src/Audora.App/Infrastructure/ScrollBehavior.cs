using System.Windows;
using System.Windows.Input;

namespace Audora.App.Infrastructure;

/// <summary>
/// Lets the mouse wheel keep scrolling the page while the pointer is over a strip that slides sideways.
/// Without this, the strip would swallow the wheel and the page would seem stuck.
/// </summary>
public static class ScrollBehavior
{
    public static readonly DependencyProperty ForwardWheelProperty = DependencyProperty.RegisterAttached(
        "ForwardWheel", typeof(bool), typeof(ScrollBehavior), new PropertyMetadata(false, OnForwardWheelChanged));

    public static bool GetForwardWheel(DependencyObject element) => (bool)element.GetValue(ForwardWheelProperty);

    public static void SetForwardWheel(DependencyObject element, bool value) => element.SetValue(ForwardWheelProperty, value);

    private static void OnForwardWheelChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not UIElement target)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            target.PreviewMouseWheel += OnWheel;
        }
        else
        {
            target.PreviewMouseWheel -= OnWheel;
        }
    }

    private static void OnWheel(object sender, MouseWheelEventArgs e)
    {
        if (e.Handled || sender is not FrameworkElement element || element.Parent is not UIElement parent)
        {
            return;
        }

        e.Handled = true;
        parent.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
        {
            RoutedEvent = UIElement.MouseWheelEvent,
            Source = sender,
        });
    }
}
