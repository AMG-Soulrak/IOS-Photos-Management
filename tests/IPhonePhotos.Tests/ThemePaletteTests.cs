using IPhonePhotos.Core;
using Xunit;

namespace IPhonePhotos.Tests;

public class ThemePaletteTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Text_and_accents_keep_a_readable_contrast_on_cards_and_page(bool dark)
    {
        foreach (var text in new[] { "Label", "Muted", "Accent", "Danger", "Success" })
            foreach (var surface in new[] { "CardBrush", "PageBrush", "FieldBrush" })
                Assert.True(ThemePalette.Contrast(ThemePalette.Get(text, dark), ThemePalette.Get(surface, dark)) >= 4.5,
                    $"{text} sobre {surface} ({(dark ? "oscuro" : "claro")}) no llega a 4,5:1");
        Assert.True(ThemePalette.Contrast(ThemePalette.Get("OnAccent", dark), ThemePalette.Get("Accent", dark)) >= 4.5, "El texto del botón principal no se lee");
    }
}
