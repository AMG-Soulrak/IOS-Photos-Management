using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using IPhonePhotos.Core.Organize;
using IPhonePhotos.Core.Transfer;

namespace IPhonePhotos.App;

/// <summary>
/// Inicio: el estado de la biblioteca de un vistazo (fotos, tamaño, última copia) y un botón grande para copiar lo nuevo,
/// con sugerencias que salen de los datos ya leídos. Se construye en código, como PeopleView.
/// </summary>
public sealed class StartView : UserControl
{
    /// <summary>Días sin copiar a partir de los cuales se avisa.</summary>
    public const int StaleDays = 30;

    private readonly TextBlock _stats = new() { FontSize = 15, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 4) };
    private readonly TextBlock _last = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 16) };
    private readonly StackPanel _tips = new();
    public event Action? CopyRequested;
    public event Action? ReviewCapturesRequested;

    public StartView()
    {
        var copy = new Button { Content = "Copiar lo nuevo del iPhone", FontSize = 16, Padding = new Thickness(24, 12, 24, 12), HorizontalAlignment = HorizontalAlignment.Left };
        copy.SetResourceReference(StyleProperty, "PrimaryButton");
        AutomationProperties.SetAutomationId(copy, "StartCopy");
        copy.Click += (_, _) => CopyRequested?.Invoke();
        var title = new TextBlock { Text = "Inicio", FontSize = 20, FontWeight = FontWeights.SemiBold };
        AutomationProperties.SetAutomationId(_stats, "StartStats");
        var tipsTitle = new TextBlock { Text = "Sugerencias", FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 24, 0, 6) };
        Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = new StackPanel { Children = { title, _stats, _last, copy, tipsTitle, _tips } } };
    }

    public static string LastCopyText(string root, DateTime now)
    {
        var report = Path.Combine(root, TransferSession.LastCopyReportName);
        if (!File.Exists(report)) return "Todavía no hay ninguna copia en esta carpeta.";
        var when = File.GetLastWriteTime(report);
        var days = (int)(now - when).TotalDays;
        return $"Última copia: {when:d 'de' MMMM 'de' yyyy}" + (days == 0 ? " (hoy)." : days == 1 ? " (ayer)." : $" (hace {days} días).")
               + (days >= StaleDays ? $" Hace más de {StaleDays} días: conviene copiar lo nuevo." : "");
    }

    public void SetLibrary(string root, AlbumData data)
    {
        var photos = data.Items.Count;
        var bytes = data.Items.Sum(i => i.Media.Size);
        _stats.Text = $"{photos:N0} fotos y {data.VideosAndOthers:N0} vídeos u otros archivos · {Format.Bytes(bytes)} de fotos.";
        _last.Text = LastCopyText(root, DateTime.Now);
        _tips.Children.Clear();
        var captures = data.Items.Count(DiscardService.IsScreenshot);
        if (captures > 0) AddTip($"{captures:N0} posibles capturas de pantalla por revisar.", "Revisar…", () => ReviewCapturesRequested?.Invoke());
        var noPlace = data.HasPlaceNames ? data.Items.Count(i => i.Lat == null) : 0;
        if (noPlace > 0) AddTip($"{noPlace:N0} fotos sin ubicación GPS (no saldrán en «Por lugar»).", null, null);
        if (_tips.Children.Count == 0) AddTip("Nada pendiente: la biblioteca está al día.", null, null);
    }

    private void AddTip(string text, string? action, Action? onClick)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
        row.Children.Add(new TextBlock { Text = "• " + text, VerticalAlignment = VerticalAlignment.Center });
        if (action != null)
        {
            var b = new Button { Content = action, Margin = new Thickness(12, 0, 0, 0), Padding = new Thickness(10, 3, 10, 3) };
            b.SetResourceReference(StyleProperty, "TextButton");
            b.Click += (_, _) => onClick!();
            row.Children.Add(b);
        }
        _tips.Children.Add(row);
    }
}
