using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace IPhonePhotos.App;

/// <summary>
/// Cuadro de mensaje propio con los colores de la app (el de Windows siempre sale claro, también en modo oscuro).
/// Misma forma que <see cref="Dialog.Show(string)"/>: texto, título, botones, icono y resultado.
/// </summary>
public static class Dialog
{
    public static MessageBoxResult Show(string text, string caption = "IOS Photos", MessageBoxButton buttons = MessageBoxButton.OK,
        MessageBoxImage image = MessageBoxImage.None, MessageBoxResult defaultResult = MessageBoxResult.None)
        => Show(null, text, caption, buttons, image, defaultResult);

    public static MessageBoxResult Show(Window? owner, string text, string caption = "IOS Photos", MessageBoxButton buttons = MessageBoxButton.OK,
        MessageBoxImage image = MessageBoxImage.None, MessageBoxResult defaultResult = MessageBoxResult.None)
    {
        var result = buttons == MessageBoxButton.YesNo || buttons == MessageBoxButton.YesNoCancel ? MessageBoxResult.No
            : buttons == MessageBoxButton.OKCancel ? MessageBoxResult.Cancel : MessageBoxResult.OK;
        var window = new Window
        {
            Title = caption,
            SizeToContent = SizeToContent.WidthAndHeight,
            MaxWidth = 560,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = owner == null,
            WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
            Owner = owner is { IsLoaded: true } ? owner : null,
        };
        window.SetResourceReference(Control.BackgroundProperty, "PageBrush");
        window.SetResourceReference(Control.ForegroundProperty, "Label");

        var body = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = 500, Margin = new Thickness(24, 22, 24, 18) };
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(24, 0, 24, 18) };

        Button Add(string label, MessageBoxResult value, bool primary, bool cancel)
        {
            var b = new Button { Content = label, MinWidth = 88, Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(14, 6, 14, 6), IsCancel = cancel, IsDefault = primary };
            b.SetResourceReference(FrameworkElement.StyleProperty, primary ? "PrimaryButton" : "SecondaryButton");
            AutomationProperties.SetAutomationId(b, "Dialog" + value);
            b.Click += (_, _) => { result = value; window.Close(); };
            row.Children.Add(b);
            return b;
        }

        switch (buttons)
        {
            case MessageBoxButton.OK: Add("Aceptar", MessageBoxResult.OK, true, true); break;
            case MessageBoxButton.OKCancel: Add("Aceptar", MessageBoxResult.OK, true, false); Add("Cancelar", MessageBoxResult.Cancel, false, true); break;
            case MessageBoxButton.YesNo:
                Add("Sí", MessageBoxResult.Yes, defaultResult != MessageBoxResult.No, false);
                Add("No", MessageBoxResult.No, defaultResult == MessageBoxResult.No, true); break;
            default:
                Add("Sí", MessageBoxResult.Yes, true, false); Add("No", MessageBoxResult.No, false, false); Add("Cancelar", MessageBoxResult.Cancel, false, true); break;
        }

        var panel = new StackPanel { Children = { body, row } };
        window.Content = panel;
        window.KeyDown += (_, e) => { if (e.Key == Key.Escape && buttons == MessageBoxButton.OK) window.Close(); };
        window.ShowDialog();
        return result;
    }
}
