using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using IPhonePhotos.Core;
using IPhonePhotos.Core.Conversion;
using IPhonePhotos.Core.Organize;
using IPhonePhotos.Core.Transfer;

namespace IPhonePhotos.App;

/// <summary>
/// Vídeos: los más grandes de la biblioteca con una miniatura, su duración y su tamaño; los enormes (≥ 500 MB) van marcados.
/// Un clic abre el vídeo con el reproductor de Windows. No mueve ni borra nada.
/// </summary>
public sealed class VideosView : UserControl
{
    private const int Shown = 40;
    private readonly WrapPanel _grid = new() { Margin = new Thickness(0, 8, 0, 0) };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
    private readonly Button _load = new() { Content = "Cargar miniaturas", Padding = new Thickness(14, 6, 14, 6), HorizontalAlignment = HorizontalAlignment.Left };
    private CancellationTokenSource _cts = new();
    private string _root = "";
    private IReadOnlyList<LocalMedia> _videos = Array.Empty<LocalMedia>();

    public VideosView()
    {
        _status.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
        AutomationProperties.SetLiveSetting(_status, AutomationLiveSetting.Polite);
        AutomationProperties.SetAutomationId(_status, "VideosStatus");
        AutomationProperties.SetAutomationId(_load, "VideosLoad");
        var title = new TextBlock { Text = "Vídeos", FontSize = 20, FontWeight = FontWeights.SemiBold };
        _load.Click += async (_, _) => await LoadAsync();
        var head = new StackPanel { Children = { title, _status, _load } };
        var root = new DockPanel();
        DockPanel.SetDock(head, Dock.Top);
        root.Children.Add(head);
        root.Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _grid });
        Content = root;
    }

    public void SetLibrary(string root, AlbumData data)
    {
        _cts.Cancel();
        _root = root;
        _videos = data.Videos ?? Array.Empty<LocalMedia>();
        _grid.Children.Clear();
        var big = _videos.Count(v => v.Size >= AlbumData.BigVideoBytes);
        _status.Text = _videos.Count == 0
            ? "No hay vídeos en la biblioteca."
            : $"{_videos.Count:N0} vídeos ({Format.Bytes(_videos.Sum(v => v.Size))}). " +
              (big > 0 ? $"{big:N0} son enormes (más de {Format.Bytes(AlbumData.BigVideoBytes)}). " : "") +
              $"Se enseñan los {Math.Min(Shown, _videos.Count)} más grandes.";
        _load.IsEnabled = _videos.Count > 0;
    }

    private async Task LoadAsync()
    {
        _cts.Cancel();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;
        _grid.Children.Clear();
        _load.IsEnabled = false;
        var root = _root;
        try
        {
            foreach (var v in _videos.Take(Shown))
            {
                ct.ThrowIfCancellationRequested();
                var path = Path.Combine(root, v.RelativePath);
                var card = MakeCard(v, path);
                _grid.Children.Add(card.Frame);
                try
                {
                    using var grabber = new LiveFrameGrabber();
                    await grabber.OpenAsync(path);
                    card.Info.Text = $"{Duration(grabber.Duration)} · {Format.Bytes(v.Size)}";
                    var frame = await grabber.GrabAsync(TimeSpan.FromSeconds(Math.Min(1, grabber.Duration.TotalSeconds / 2)), 220);
                    card.Image.Source = frame;
                }
                catch (Exception ex) when (ex is InvalidOperationException or TimeoutException or IOException)
                {
                    card.Info.Text = Format.Bytes(v.Size) + " · sin miniatura (Windows no puede abrirlo)";
                }
            }
        }
        catch (OperationCanceledException) { /* cambió la biblioteca: se vuelve a empezar al pulsar */ }
        finally { _load.IsEnabled = _videos.Count > 0; }
    }

    private static string Duration(TimeSpan t) => t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{t.Minutes}:{t.Seconds:00}";

    private sealed record VideoCard(Border Frame, Image Image, TextBlock Info);

    private VideoCard MakeCard(LocalMedia v, string path)
    {
        var big = v.Size >= AlbumData.BigVideoBytes;
        var image = new Image { Width = 220, Height = 124, Stretch = Stretch.UniformToFill };
        var name = new TextBlock { Text = Path.GetFileName(v.RelativePath), FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(6, 4, 6, 0) };
        var info = new TextBlock { Text = Format.Bytes(v.Size), FontSize = 12, Margin = new Thickness(6, 0, 6, 6) };
        if (big) info.SetResourceReference(TextBlock.ForegroundProperty, "Danger"); else info.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
        var frame = new Border { Width = 232, Margin = new Thickness(0, 0, 8, 8), BorderThickness = new Thickness(1), Cursor = System.Windows.Input.Cursors.Hand, Child = new StackPanel { Children = { image, name, info } } };
        frame.SetResourceReference(Border.BorderBrushProperty, "Stroke");
        AutomationProperties.SetName(frame, $"{name.Text}, {(big ? "vídeo enorme, " : "")}{Format.Bytes(v.Size)}. Pulsa Intro para abrir.");
        frame.Focusable = true;
        frame.MouseLeftButtonUp += (_, _) => Open(path);
        frame.KeyDown += (_, e) => { if (e.Key is System.Windows.Input.Key.Enter or System.Windows.Input.Key.Space) { Open(path); e.Handled = true; } };
        return new VideoCard(frame, image, info);
    }

    private static void Open(string path)
    {
        try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or FileNotFoundException)
        {
            Dialog.Show("No se pudo abrir el vídeo: " + ex.Message);
        }
    }
}
