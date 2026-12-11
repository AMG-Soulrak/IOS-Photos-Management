using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using IPhonePhotos.Core;

namespace IPhonePhotos.App;

/// <summary>
/// Asistente de primera vez en 3 pasos: carpeta de las fotos, conectar el iPhone y copiar. Solo se enseña si todavía no hay
/// ninguna copia en la carpeta y el usuario no lo ha cerrado antes con «No volver a mostrar».
/// </summary>
public sealed class WelcomeWindow : Window
{
    public enum Outcome { Close, OpenHelp, OpenCopy }

    private static readonly string[] Titles =
    {
        "1 de 3 · Elige dónde guardar las fotos",
        "2 de 3 · Conecta el iPhone",
        "3 de 3 · Copia",
    };

    private readonly PortableSettings _settings;
    private readonly TextBlock _title = new() { FontSize = 18, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 12) };
    private readonly ContentControl _page = new() { MinHeight = 150 };
    private readonly TextBlock _folder = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) };
    private readonly Button _back = Btn("Atrás", false);
    private readonly Button _next = Btn("Siguiente", true);
    private int _step;

    public Outcome Result { get; private set; } = Outcome.Close;

    public WelcomeWindow(PortableSettings settings, string folder)
    {
        _settings = settings;
        Title = "Bienvenido a IOS Photos";
        Width = 560;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        this.SetResourceReference(BackgroundProperty, "PageBrush");
        this.SetResourceReference(ForegroundProperty, "Label");
        _folder.Text = "Carpeta de las fotos: " + folder;
        AutomationProperties.SetAutomationId(_folder, "WelcomeFolder");
        AutomationProperties.SetAutomationId(_next, "WelcomeNext");
        AutomationProperties.SetAutomationId(_back, "WelcomeBack");

        var skip = new Button { Content = "No volver a mostrar", Padding = new Thickness(10, 6, 10, 6) };
        skip.SetResourceReference(StyleProperty, "TextButton");
        AutomationProperties.SetAutomationId(skip, "WelcomeSkip");
        skip.Click += (_, _) => { _settings.WelcomeDone = true; _settings.Save(); Close(); };
        _back.Click += (_, _) => Go(_step - 1);
        _next.Click += (_, _) => { if (_step == 2) Finish(); else Go(_step + 1); };

        var buttons = new DockPanel { Margin = new Thickness(0, 16, 0, 0) };
        DockPanel.SetDock(skip, Dock.Left);
        var right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Children = { _back, _next } };
        buttons.Children.Add(skip);
        buttons.Children.Add(right);
        Content = new StackPanel { Margin = new Thickness(24, 20, 24, 18), Children = { _title, _page, buttons } };
        Go(0);
    }

    private static Button Btn(string text, bool primary)
    {
        var b = new Button { Content = text, MinWidth = 96, Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(14, 6, 14, 6) };
        b.SetResourceReference(StyleProperty, primary ? "PrimaryButton" : "SecondaryButton");
        return b;
    }

    private static TextBlock Text(string s) => new() { Text = s, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) };

    private void Go(int step)
    {
        _step = Math.Clamp(step, 0, 2);
        _title.Text = Titles[_step];
        _back.Visibility = _step == 0 ? Visibility.Collapsed : Visibility.Visible;
        _next.Content = _step == 2 ? "Copiar ahora" : "Siguiente";
        var panel = new StackPanel();
        switch (_step)
        {
            case 0:
                panel.Children.Add(Text("Aquí se guardarán las fotos y vídeos del iPhone. La app nunca borra nada del teléfono."));
                panel.Children.Add(_folder);
                var pick = Btn("Cambiar carpeta…", false);
                pick.Margin = new Thickness(0);
                pick.HorizontalAlignment = HorizontalAlignment.Left;
                AutomationProperties.SetAutomationId(pick, "WelcomePick");
                pick.Click += (_, _) => PickFolder();
                panel.Children.Add(pick);
                break;
            case 1:
                panel.Children.Add(Text("Conecta el iPhone con el cable, desbloquéalo y pulsa «Confiar en este ordenador» cuando lo pregunte."));
                panel.Children.Add(Text("En Windows hace falta «Apple Devices» (Microsoft Store). Si algo falla, la ayuda de conexión te dice la causa y qué hacer."));
                var help = Btn("Ayuda de conexión", false);
                help.Margin = new Thickness(0);
                help.HorizontalAlignment = HorizontalAlignment.Left;
                AutomationProperties.SetAutomationId(help, "WelcomeHelp");
                help.Click += (_, _) => { Result = Outcome.OpenHelp; Done(); };
                panel.Children.Add(help);
                break;
            default:
                panel.Children.Add(Text("Pulsa «Copiar ahora»: se abre la ventana de copia. Si quieres ensayar antes, usa «Prueba de humo (20 archivos)»: copia 20 archivos de muestra a una carpeta temporal y comprueba que todo funciona."));
                panel.Children.Add(Text("La primera copia puede tardar; si se corta, continúa donde lo dejó."));
                break;
        }
        _page.Content = panel;
    }

    private void PickFolder()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog { Title = "Carpeta para las fotos" };
        if (dialog.ShowDialog(this) != true) return;
        _settings.Destination = dialog.FolderName;
        _settings.Save();
        _folder.Text = "Carpeta de las fotos: " + dialog.FolderName;
    }

    private void Finish() { Result = Outcome.OpenCopy; Done(); }

    private void Done() { _settings.WelcomeDone = true; _settings.Save(); Close(); }

    public static bool ShouldShow(PortableSettings settings, string folder)
    {
        try { return !settings.WelcomeDone && !Core.Transfer.CopyReport.HasPreviousCopy(Path.GetFullPath(folder)); } catch { return false; }
    }
}
