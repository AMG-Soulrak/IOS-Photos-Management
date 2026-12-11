namespace IPhonePhotos.Core;

/// <summary>Los colores de la app en modo claro y oscuro (la ventana los aplica; aquí se pueden comprobar sin abrir nada).</summary>
public static class ThemePalette
{
    public static readonly (string Key, string Light, string Dark)[] Colors =
    {
        ("PageBrush", "#F3F3F3", "#1C1C1C"),
        ("CardBrush", "#FFFFFF", "#2A2A2A"),
        ("FieldBrush", "#FFFFFF", "#333333"),
        ("ControlBrush", "#FBFBFB", "#363636"),
        ("ControlHover", "#F3F3F3", "#404040"),
        ("Stroke", "#E0E0E0", "#4A4A4A"),
        ("NavSelected", "#E6E6E6", "#383838"),
        ("Accent", "#005FB8", "#5AA3F0"),   // oscuro: ≥ 4,5:1 como texto sobre tarjetas y controles
        ("OnAccent", "#FFFFFF", "#000000"), // texto sobre Accent (botón principal): ≥ 4,5:1 en los dos modos
        ("AccentTint", "#EAF2FB", "#1F3A56"),
        ("Danger", "#C42B1C", "#F28B82"),
        ("DangerTint", "#FDE7E9", "#4A2522"),
        ("Success", "#0F7B0F", "#6CCB5F"),
        ("Label", "#000000", "#F2F2F2"),
        ("Muted", "#616161", "#A6A6A6"),
        ("Line", "#E5E5E5", "#3C3C3C"),
    };

    /// <summary>Relación de contraste WCAG entre dos colores «#RRGGBB» (4,5 es el mínimo para texto normal).</summary>
    public static double Contrast(string a, string b)
    {
        var (la, lb) = (Luminance(a), Luminance(b));
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static double Luminance(string hex)
    {
        double Channel(int i)
        {
            var c = Convert.ToInt32(hex.Substring(1 + 2 * i, 2), 16) / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel(0) + 0.7152 * Channel(1) + 0.0722 * Channel(2);
    }

    public static string Get(string key, bool dark)
    {
        var c = Colors.Single(x => x.Key == key);
        return dark ? c.Dark : c.Light;
    }
}
