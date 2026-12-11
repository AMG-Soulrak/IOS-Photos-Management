using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using Xunit;

namespace IPhonePhotos.UiTests;

[Trait("Category", "Ui")]
public class ShellTests : IClassFixture<AppFixture>
{
    private readonly AppFixture _f;
    public ShellTests(AppFixture f) => _f = f;

    private AutomationElement? ById(string id, int seconds = 15)
        => FlaUI.Core.Tools.Retry.WhileNull(() => _f.Main.FindFirstDescendant(c => c.ByAutomationId(id)), TimeSpan.FromSeconds(seconds)).Result;

    private void GoAlbum() => ById("NavAlbum")!.Patterns.SelectionItem.Pattern.Select();

    [Fact]
    public void Abre_en_Inicio_con_el_estado_de_la_biblioteca()
    {
        Assert.Equal("IOS Photos", _f.Main.Title);
        ById("NavStart")!.Patterns.SelectionItem.Pattern.Select(); // otras pruebas comparten la ventana y pueden dejarla en otra página
        var stats = ById("StartStats");
        Assert.NotNull(stats);
        Assert.True(FlaUI.Core.Tools.Retry.WhileFalse(() => stats!.Name.Contains("6 fotos"), TimeSpan.FromSeconds(30)).Success,
            "Inicio no muestra el recuento de fotos: " + stats!.Name);
        Assert.NotNull(ById("StartCopy"));
    }

    [Fact]
    public void El_album_carga_las_fotos_de_la_carpeta()
    {
        GoAlbum();
        Assert.NotNull(ById("NavAlbum"));
        var status = ById("AlbumStatus");
        Assert.NotNull(status);
        // «Cargando…» pasa a un recuento cuando termina de leer la carpeta.
        Assert.True(FlaUI.Core.Tools.Retry.WhileTrue(() => status!.Name.StartsWith("Cargando"), TimeSpan.FromSeconds(30)).Success,
            "El álbum se quedó en «Cargando…»");
    }

    [Fact]
    public void Ampliar_abre_la_vista_grande_y_Esc_la_cierra()
    {
        GoAlbum();
        var thumbs = FlaUI.Core.Tools.Retry.WhileEmpty(() => _f.Main.FindAllDescendants(c => c.ByName("Fotos")), TimeSpan.FromSeconds(30)).Result;
        Assert.NotEmpty(thumbs ?? Array.Empty<AutomationElement>());
        var expand = FlaUI.Core.Tools.Retry.WhileNull(
            () => _f.Main.FindFirstDescendant(c => c.ByControlType(ControlType.Button).And(c.ByName("Ampliar", FlaUI.Core.Definitions.PropertyConditionFlags.MatchSubstring))),
            TimeSpan.FromSeconds(30)).Result;
        Assert.NotNull(expand);
                expand!.AsButton().Invoke();
        Assert.True(FlaUI.Core.Tools.Retry.WhileFalse(() => _f.Main.ModalWindows.Length > 0, TimeSpan.FromSeconds(10)).Success,
            "La vista grande no se abrió.");
        Keyboard.Press(VirtualKeyShort.ESCAPE);
        Assert.True(FlaUI.Core.Tools.Retry.WhileFalse(() => _f.Main.ModalWindows.Length == 0, TimeSpan.FromSeconds(10)).Success,
            "Esc no cerró la vista grande.");
    }

    [Fact]
    public void Los_botones_de_la_barra_lateral_tienen_nombre_accesible()
    {
        foreach (var id in new[] { "NavStart", "NavAlbum", "NavReview", "ShellDownload", "ShellHelp", "ShellTheme", "ShellFolder" })
        {
            var el = ById(id);
            Assert.NotNull(el);
            Assert.False(string.IsNullOrWhiteSpace(el!.Name), $"{id} no tiene nombre accesible");
        }
    }
    [Fact]
    public void Revisar_reune_repetidas_capturas_y_personas()
    {
        ById("NavReview")!.Patterns.SelectionItem.Pattern.Select();
        foreach (var id in new[] { "ReviewTabDuplicates", "ReviewTabDiscard", "ReviewTabPeople", "ReviewTabVideos" })
            Assert.NotNull(ById(id));
        ById("NavStart")!.Patterns.SelectionItem.Pattern.Select();
    }

    [Fact]
    public void Con_Tab_se_recorre_la_barra_lateral_en_orden_y_se_llega_al_contenido()
    {
        ById("NavStart")!.Patterns.SelectionItem.Pattern.Select();
        _f.Main.Focus();
        var seen = new List<string>();
        for (var i = 0; i < 40 && !seen.Contains("StartCopy"); i++)
        {
            Keyboard.Press(VirtualKeyShort.TAB);
            Thread.Sleep(60);
            var id = _f.Main.Automation.FocusedElement()?.Properties.AutomationId.ValueOrDefault;
            if (!string.IsNullOrEmpty(id)) seen.Add(id);
        }
        Assert.True(seen.Contains("StartCopy"), "Foco visitado: " + string.Join(", ", seen)); // el contenido se alcanza sin ratón
        Assert.True(seen.IndexOf("NavAlbum") < seen.IndexOf("NavReview") && seen.IndexOf("NavReview") < seen.IndexOf("StartCopy"),
            "La barra lateral debe recorrerse en orden y antes que el contenido: " + string.Join(", ", seen));
    }

    [Fact]
    public void Ayuda_de_conexion_abre_con_su_comprobacion_y_sus_botones()
    {
        ById("ShellHelp")!.AsButton().Invoke();
        var help = FlaUI.Core.Tools.Retry.WhileNull(
            () => _f.Main.FindFirstDescendant(c => c.ByControlType(ControlType.Window).And(c.ByName("Conectar tu iPhone o iPad")))?.AsWindow(), // ventana con dueño: cuelga de la principal
            TimeSpan.FromSeconds(10)).Result;
        Assert.NotNull(help);
        try
        {
            Assert.NotNull(help!.FindFirstDescendant(c => c.ByControlType(ControlType.Button).And(c.ByName("Reintentar"))));
            Assert.NotNull(help.FindFirstDescendant(c => c.ByControlType(ControlType.Button).And(c.ByName("Diagnóstico"))));
        }
        finally { help!.Close(); }
    }

    [Fact]
    public void A_960x700_los_botones_principales_caben_en_la_ventana()
    {
        ById("NavStart")!.Patterns.SelectionItem.Pattern.Select();
        _f.Main.Patterns.Window.Pattern.SetWindowVisualState(WindowVisualState.Normal);
        _f.Main.Patterns.Transform.Pattern.Resize(960, 700);
        Thread.Sleep(400);
        var win = _f.Main.BoundingRectangle;
        foreach (var id in new[] { "NavStart", "NavAlbum", "NavReview", "ShellDownload", "ShellHelp", "StartCopy" })
        {
            var r = ById(id)!.BoundingRectangle;
            Assert.True(r.Width > 0 && r.Left >= win.Left && r.Right <= win.Right, $"{id} se sale por los lados a 960×700 ({r} en {win})");
        }
        if (Environment.GetEnvironmentVariable("IPHOTOS_UI_CAPTURES") is { Length: > 0 } startDir)
        {
            FlaUI.Core.Capturing.Capture.Element(_f.Main).ToFile(System.IO.Path.Combine(startDir, "inicio-960x700.png"));
            ById("ShellTheme")!.AsButton().Invoke(); // el otro modo, para revisar los dos
            Thread.Sleep(300);
            FlaUI.Core.Capturing.Capture.Element(_f.Main).ToFile(System.IO.Path.Combine(startDir, "inicio-960x700-otro-modo.png"));
            ById("ShellTheme")!.AsButton().Invoke();
        }
        GoAlbum();
        Thread.Sleep(300);
        foreach (var id in new[] { "AlbumKind", "AlbumFilter", "AlbumByDate", "AlbumByPlace" })
        {
            var r = ById(id)!.BoundingRectangle;
            Assert.True(r.Width > 0 && r.Right <= win.Right, $"{id} se sale por la derecha a 960×700 ({r} en {win})");
        }
        // Los botones de selección no deben quedar recortados por los filtros (pasó al añadir el filtro de tipo).
        var select = ById("AlbumSelectAll")!.BoundingRectangle;
        Assert.True(select.Width >= 100, $"«Seleccionar todas» sale recortado a 960×700 ({select.Width} px)");
        if (Environment.GetEnvironmentVariable("IPHOTOS_UI_CAPTURES") is { Length: > 0 } dir)
            FlaUI.Core.Capturing.Capture.Element(_f.Main).ToFile(System.IO.Path.Combine(dir, "album-960x700.png"));
        ById("NavStart")!.Patterns.SelectionItem.Pattern.Select();
    }

    /// <summary>Solo con IPHOTOS_UI_CAPTURES: capturas de Revisar (cada pestaña) y de la ventana de copia, para revisarlas a ojo.</summary>
    [Fact]
    public void Capturas_de_Revisar_y_de_la_ventana_de_copia()
    {
        if (Environment.GetEnvironmentVariable("IPHOTOS_UI_CAPTURES") is not { Length: > 0 } dir) return;
        ById("NavReview")!.Patterns.SelectionItem.Pattern.Select();
        foreach (var tab in new[] { "ReviewTabDuplicates", "ReviewTabDiscard", "ReviewTabPeople", "ReviewTabVideos" })
        {
            ById(tab)!.Patterns.SelectionItem.Pattern.Select();
            Thread.Sleep(400);
            if (tab == "ReviewTabVideos" && ById("VideosLoad", 2) is { IsEnabled: true } load)
            {
                load.AsButton().Invoke();
                Thread.Sleep(14000); // abrir cada vídeo (hasta 10 s si Windows no puede) y sacar el fotograma tarda
            }
            FlaUI.Core.Capturing.Capture.Element(_f.Main).ToFile(System.IO.Path.Combine(dir, $"revisar-{tab}.png"));
        }
        ById("NavStart")!.Patterns.SelectionItem.Pattern.Select();
        // Cuadro de mensaje propio: la pregunta de «Buscar versión nueva» (se contesta «No»: no sale a la red).
        ById("StartUpdate")!.AsButton().Invoke();
        var dlg = FlaUI.Core.Tools.Retry.WhileNull(() => _f.Main.ModalWindows.FirstOrDefault(), TimeSpan.FromSeconds(10)).Result;
        if (dlg != null)
        {
            Thread.Sleep(300);
            FlaUI.Core.Capturing.Capture.Element(dlg).ToFile(System.IO.Path.Combine(dir, "dialogo.png"));
            dlg.FindFirstDescendant(c => c.ByAutomationId("DialogNo"))!.AsButton().Invoke();
        }
        ById("ShellDownload")!.AsButton().Invoke();
        var copy = FlaUI.Core.Tools.Retry.WhileNull(
            () => _f.Main.FindFirstDescendant(c => c.ByControlType(ControlType.Window).And(c.ByAutomationId("DownloadWindow")))?.AsWindow()
                  ?? _f.Main.FindFirstDescendant(c => c.ByControlType(ControlType.Window))?.AsWindow(), TimeSpan.FromSeconds(10)).Result;
        if (copy == null) return;
        Thread.Sleep(800);
        FlaUI.Core.Capturing.Capture.Element(copy).ToFile(System.IO.Path.Combine(dir, "ventana-copia.png"));
        copy.Close();
    }

    [Fact]
    public void La_barra_lateral_cambia_de_seccion_y_vuelve_a_Inicio()
    {
        foreach (var id in new[] { "NavReview", "NavAlbum", "NavStart" })
        {
            var el = ById(id);
            Assert.NotNull(el);
            el!.Patterns.SelectionItem.Pattern.Select();
            Assert.True(FlaUI.Core.Tools.Retry.WhileFalse(() => el.Patterns.SelectionItem.Pattern.IsSelected.Value, TimeSpan.FromSeconds(5)).Success,
                $"{id} no quedó seleccionado");
        }
        Assert.NotNull(ById("StartCopy"));
    }
}
