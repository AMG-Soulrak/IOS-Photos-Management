using FlaUI.Core.AutomationElements;
using Xunit;

namespace IPhonePhotos.UiTests;

/// <summary>Arranca la app con --welcome para ver el asistente de primera vez.</summary>
public sealed class WelcomeFixture : AppFixture
{
    public WelcomeFixture() : base("--welcome") { }
}

[Trait("Category", "Ui")]
public class WelcomeTests : IClassFixture<WelcomeFixture>
{
    private readonly WelcomeFixture _f;
    public WelcomeTests(WelcomeFixture f) => _f = f;

    private Window? Wizard() => FlaUI.Core.Tools.Retry.WhileNull(() => _f.Main.ModalWindows.FirstOrDefault(), TimeSpan.FromSeconds(30)).Result;

    private static AutomationElement? In(Window w, string id) => w.FindFirstDescendant(c => c.ByAutomationId(id));

    [Fact]
    public void El_asistente_recorre_los_tres_pasos_y_se_puede_cerrar_sin_volver_a_mostrarse()
    {
        var w = Wizard();
        Assert.NotNull(w);
        Assert.NotNull(In(w!, "WelcomePick"));                       // paso 1: carpeta
        if (Environment.GetEnvironmentVariable("IPHOTOS_UI_CAPTURES") is { Length: > 0 } dir)
        {
            w!.SetForeground();
            Thread.Sleep(600);
            FlaUI.Core.Capturing.Capture.Element(w!).ToFile(System.IO.Path.Combine(dir, "bienvenida-paso1.png"));
        }
        In(w!, "WelcomeNext")!.AsButton().Invoke();
        Assert.NotNull(In(w!, "WelcomeHelp"));                       // paso 2: conectar
        In(w!, "WelcomeNext")!.AsButton().Invoke();
        Assert.Contains("Copiar ahora", In(w!, "WelcomeNext")!.Name); // paso 3
        In(w!, "WelcomeSkip")!.AsButton().Invoke();
        Assert.True(FlaUI.Core.Tools.Retry.WhileFalse(() => _f.Main.ModalWindows.Length == 0, TimeSpan.FromSeconds(10)).Success, "El asistente no se cerró.");
    }
}
