using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using IPhonePhotos.Core;
using IPhonePhotos.Core.Manifest;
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
    private readonly TextBlock _mirror = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
    private readonly Button _mirrorNow = new() { Content = "Copiar ahora al segundo destino", Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(0, 0, 8, 0) };
    private readonly Button _mirrorPick = new() { Content = "Elegir segundo destino…", Padding = new Thickness(14, 6, 14, 6) };
    private readonly Button _free = new() { Content = "Qué puedes liberar en el iPhone…", Padding = new Thickness(14, 6, 14, 6), HorizontalAlignment = HorizontalAlignment.Left };
    private string _root = "";
    private bool _mirroring;
    private readonly Button _undo = new() { Padding = new Thickness(14, 6, 14, 6), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 6, 0, 0) };
    private readonly Button _update = new() { Content = "Buscar versión nueva…", Padding = new Thickness(14, 6, 14, 6), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 6, 0, 0) };
    public event Action? LibraryChanged;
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
        var mirrorTitle = new TextBlock { Text = "Segundo destino (copia de seguridad)", FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 24, 0, 6) };
        AutomationProperties.SetAutomationId(_mirror, "StartMirrorStatus");
        AutomationProperties.SetAutomationId(_mirrorNow, "StartMirrorNow");
        AutomationProperties.SetAutomationId(_mirrorPick, "StartMirrorPick");
        _mirrorNow.SetResourceReference(StyleProperty, "SecondaryButton");
        _mirrorPick.SetResourceReference(StyleProperty, "SecondaryButton");
        _free.SetResourceReference(StyleProperty, "SecondaryButton");
        AutomationProperties.SetAutomationId(_free, "StartFree");
        _update.SetResourceReference(StyleProperty, "TextButton");
        AutomationProperties.SetAutomationId(_update, "StartUpdate");
        _update.Click += async (_, _) => await CheckUpdateAsync();
        _undo.SetResourceReference(StyleProperty, "SecondaryButton");
        AutomationProperties.SetAutomationId(_undo, "StartUndo");
        _undo.Click += (_, _) => UndoLast();
        _free.Click += async (_, _) => await ShowFreeUpAsync();
        _mirrorNow.Click += async (_, _) => await MirrorAsync();
        _mirrorPick.Click += (_, _) => PickMirror();
        Content = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = new StackPanel { Children = { title, _stats, _last, copy, tipsTitle, _tips, mirrorTitle, _mirror,
                new WrapPanel { Children = { _mirrorNow, _mirrorPick } },
                new TextBlock { Text = "Liberar espacio en el iPhone", FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 24, 0, 6) },
                _free, _undo,
                new TextBlock { Text = "Versión", FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 24, 0, 6) },
                _update } }
        };
    }

    /// <summary>Texto sobre el espejo: dónde está, cuándo se hizo y aviso si hace más de <see cref="StaleDays"/> días.</summary>
    public static string MirrorText(string? mirror, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(mirror)) return "Sin segundo destino. Tener una sola copia en este PC es el mayor riesgo: elige un disco externo.";
        var marker = Directory.Exists(mirror) ? MirrorService.LastMirror(mirror) : null;
        if (marker == null) return $"Segundo destino: {mirror}. Todavía no se ha copiado nada" + (Directory.Exists(mirror) ? "." : " (la carpeta no está: ¿el disco está conectado?).");
        var when = File.GetLastWriteTime(marker);
        var days = (int)(now - when).TotalDays;
        return $"Segundo destino: {mirror}. Última copia: {when:d 'de' MMMM 'de' yyyy}." + (days >= StaleDays ? $" Hace más de {StaleDays} días: conviene copiar." : "");
    }

    private async Task CheckUpdateAsync()
    {
        var owner = Window.GetWindow(this);
        if (Dialog.Show(owner, "Se consultará en GitHub cuál es la última versión publicada (no se envía nada tuyo y no se descarga nada). ¿Continuar?",
                "Buscar versión nueva", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        _update.IsEnabled = false;
        try
        {
            var current = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0);
            var r = await UpdateCheck.CheckAsync(current, CancellationToken.None);
            if (r.Newer && r.PageUrl.StartsWith("https://github.com/", StringComparison.Ordinal)
                && Dialog.Show(owner, r.Message + " ¿Abrir la página de la versión en el navegador?", "Buscar versión nueva", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
                Process.Start(new ProcessStartInfo(r.PageUrl) { UseShellExecute = true });
            else if (!r.Newer) Dialog.Show(owner, r.Message, "Buscar versión nueva");
        }
        finally { _update.IsEnabled = true; }
    }

    private void UndoLast()
    {
        var last = UndoJournal.Last(_root);
        if (last == null) return;
        if (Dialog.Show(Window.GetWindow(this), $"Se devolverán a su sitio {last.Moves.Count:N0} archivos ({last.Label.ToLowerInvariant()}). No se borra ni se pisa nada. ¿Continuar?",
                "Deshacer la última limpieza", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        using var gate = LibraryGate.TryEnter("deshacer la limpieza");
        if (gate == null) { Dialog.Show(Window.GetWindow(this), LibraryGate.BusyMessage); return; }
        try
        {
            using var store = FileMover.OpenExistingManifest(_root);
            var r = UndoJournal.UndoLast(_root, store, new ActivityLog());
            Dialog.Show(Window.GetWindow(this), r == null ? "No había nada que deshacer." : $"Devueltos {r.Moved:N0} archivos a su sitio." + (r.Failed.Count > 0 ? $" {r.Failed.Count} no se pudieron mover." : ""));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException) { Dialog.Show(Window.GetWindow(this), "No se pudo deshacer: " + ex.Message); }
        LibraryChanged?.Invoke();
    }

    private async Task ShowFreeUpAsync()
    {
        if (_root == "") return;
        _free.IsEnabled = false;
        try
        {
            var root = _root;
            var report = await Task.Run(() => FreeUpReport.Build(root));
            var text = report.Summary;
            if (report.Files > 0)
            {
                var list = Path.Combine(root, ManifestStore.FolderName, $"liberables-{DateTime.Now:yyyyMMdd}.txt");
                File.WriteAllText(list, report.ListText);
                text += Environment.NewLine + Environment.NewLine + string.Join(Environment.NewLine, report.ByMonth.Take(12))
                        + Environment.NewLine + Environment.NewLine + "Lista completa guardada en: " + list;
            }
            Dialog.Show(Window.GetWindow(this), text, "Qué puedes liberar en el iPhone", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Dialog.Show(Window.GetWindow(this), "No se pudo preparar la lista: " + ex.Message); }
        finally { _free.IsEnabled = true; }
    }

    private void PickMirror()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog { Title = "Segundo destino para la copia de seguridad" };
        if (dialog.ShowDialog() != true) return;
        var s = PortableSettings.Load();
        s.MirrorFolder = dialog.FolderName;
        s.Save();
        _mirror.Text = MirrorText(s.MirrorFolder, DateTime.Now);
    }

    private async Task MirrorAsync()
    {
        var mirror = PortableSettings.Load().MirrorFolder;
        if (string.IsNullOrWhiteSpace(mirror)) { PickMirror(); mirror = PortableSettings.Load().MirrorFolder; if (string.IsNullOrWhiteSpace(mirror)) return; }
        if (_mirroring || _root == "") return;
        _mirroring = true;
        _mirrorNow.IsEnabled = false;
        try
        {
            var progress = new Progress<(int Done, int Total)>(p => _mirror.Text = $"Copiando al segundo destino… {p.Done:N0} de {p.Total:N0}");
            var r = await Task.Run(() => MirrorService.RunAsync(_root, mirror!, progress, CancellationToken.None));
            _mirror.Text = r.Failed == 0
                ? $"Copiados {r.Copied:N0} archivos ({Format.Bytes(r.Bytes)}), {r.Skipped:N0} ya estaban. Todo verificado. " + MirrorText(mirror, DateTime.Now)
                : $"{r.Failed} archivos no se pudieron copiar: {string.Join("; ", r.Problems.Take(3))}";
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException) { _mirror.Text = "No se pudo copiar: " + ex.Message; }
        finally { _mirroring = false; _mirrorNow.IsEnabled = true; }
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
        _root = root;
        _mirror.Text = MirrorText(PortableSettings.Load().MirrorFolder, DateTime.Now);
        var photos = data.Items.Count;
        var bytes = data.Items.Sum(i => i.Media.Size);
        _stats.Text = $"{photos:N0} fotos y {data.VideosAndOthers:N0} vídeos u otros archivos · {Format.Bytes(bytes)} de fotos.";
        _last.Text = LastCopyText(root, DateTime.Now);
        _tips.Children.Clear();
        var last = UndoJournal.Last(root);
        _undo.Visibility = last == null ? Visibility.Collapsed : Visibility.Visible;
        if (last != null) _undo.Content = $"Deshacer: {last.Label.ToLowerInvariant()} ({last.Moves.Count:N0} archivos, {last.When:d/M HH:mm})";
        if (!File.Exists(Path.Combine(root, TransferSession.LastCopyReportName)))
            AddTip("Primera vez: 1) comprueba la carpeta de fotos (abajo a la izquierda), 2) conecta el iPhone, desbloquéalo y pulsa «Confiar», 3) pulsa «Copiar lo nuevo del iPhone». Con «Prueba de humo» puedes ensayar con 20 archivos.", null, null);
        var captures = data.Items.Count(DiscardService.IsScreenshot);
        if (captures > 0) AddTip($"{captures:N0} posibles capturas de pantalla por revisar.", "Revisar…", () => ReviewCapturesRequested?.Invoke());
        var noPlace = data.HasPlaceNames ? data.Items.Count(i => i.Lat == null) : 0;
        if (data.BigVideos is { Count: > 0 } big)
            AddTip($"{big.Count:N0} vídeos enormes (más de {Format.Bytes(AlbumData.BigVideoBytes)}) ocupan {Format.Bytes(big.Sum(v => v.Size))}. El mayor: {Path.GetFileName(big[0].RelativePath)} ({Format.Bytes(big[0].Size)}).", null, null);
        if (noPlace > 0) AddTip($"{noPlace:N0} fotos sin ubicación GPS (no saldrán en «Por lugar»).", null, null);
        if (_tips.Children.Count == 0) AddTip("Nada pendiente: la biblioteca está al día.", null, null);
    }

    private void AddTip(string text, string? action, Action? onClick)
    {
        var row = new DockPanel { Margin = new Thickness(0, 2, 0, 2), LastChildFill = true };
        var label = new TextBlock { Text = "• " + text, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
        if (action != null)
        {
            var b = new Button { Content = action, Margin = new Thickness(12, 0, 0, 0), Padding = new Thickness(10, 3, 10, 3) };
            b.SetResourceReference(StyleProperty, "TextButton");
            b.Click += (_, _) => onClick!();
            DockPanel.SetDock(b, Dock.Right);
            row.Children.Add(b);
        }
        row.Children.Add(label); // el último ocupa el resto y parte las líneas largas
        _tips.Children.Add(row);
    }
}
