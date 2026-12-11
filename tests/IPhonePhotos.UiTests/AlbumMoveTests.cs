using System.IO;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using Xunit;

namespace IPhonePhotos.UiTests;

/// <summary>Instancia propia: esta prueba mueve fotos y no debe cambiar la biblioteca de las demás.</summary>
public sealed class MoveFixture : AppFixture { }

[Trait("Category", "Ui")]
public class AlbumMoveTests : IClassFixture<MoveFixture>
{
    private readonly MoveFixture _f;
    public AlbumMoveTests(MoveFixture f) => _f = f;

    private AutomationElement? ById(string id, int seconds = 15)
        => FlaUI.Core.Tools.Retry.WhileNull(() => _f.Main.FindFirstDescendant(c => c.ByAutomationId(id)), TimeSpan.FromSeconds(seconds)).Result;

    [Fact]
    public void Nuevo_album_marcar_todas_y_mover_deja_las_fotos_en_la_carpeta_del_album()
    {
        ById("NavAlbum")!.Patterns.SelectionItem.Pattern.Select();
        var status = ById("AlbumStatus")!;
        Assert.True(FlaUI.Core.Tools.Retry.WhileTrue(() => status.Name.StartsWith("Cargando"), TimeSpan.FromSeconds(30)).Success);

        // 1) «+ Nuevo álbum» → nombre → Crear
        ById("AlbumNew")!.AsButton().Invoke();
        var prompt = FlaUI.Core.Tools.Retry.WhileNull(() => _f.Main.ModalWindows.FirstOrDefault(), TimeSpan.FromSeconds(10)).Result;
        Assert.NotNull(prompt);
        prompt!.FindFirstDescendant(c => c.ByAutomationId("PromptBox"))!.AsTextBox().Text = "Viaje";
        prompt.FindFirstDescendant(c => c.ByAutomationId("PromptOk"))!.AsButton().Invoke();
        var albumDir = Path.Combine(_f.Photos, "Álbumes", "Viaje");
        Assert.True(FlaUI.Core.Tools.Retry.WhileFalse(() => Directory.Exists(albumDir), TimeSpan.FromSeconds(10)).Success, "No se creó la carpeta del álbum");

        // 2) Volver al grupo de fechas y marcar todas
        var groups = _f.Main.FindFirstDescendant(c => c.ByControlType(ControlType.List).And(c.ByName("Grupos")))!;
        groups.FindFirstChild(c => c.ByControlType(ControlType.ListItem))!.Patterns.SelectionItem.Pattern.Select();
        Thread.Sleep(500);
        ById("AlbumSelectAll")!.AsButton().Invoke();

        // 3) «Mover a álbum…» → elegir «Viaje» en el menú
        ById("AlbumMoveTo")!.AsButton().Invoke();
        var item = FlaUI.Core.Tools.Retry.WhileNull(
            () => _f.Automation.GetDesktop().FindFirstDescendant(c => c.ByControlType(ControlType.MenuItem).And(c.ByName("Viaje"))), TimeSpan.FromSeconds(10)).Result;
        Assert.NotNull(item);
        item!.AsMenuItem().Invoke();

        Assert.True(FlaUI.Core.Tools.Retry.WhileFalse(() => Directory.GetFiles(albumDir, "*.jpg").Length == 6, TimeSpan.FromSeconds(20)).Success,
            $"En el álbum hay {Directory.GetFiles(albumDir, "*.jpg").Length} fotos, se esperaban 6");
        Assert.Empty(Directory.GetFiles(_f.Photos, "*.jpg")); // se movieron (no se copiaron) y no se perdió ninguna
    }
}
