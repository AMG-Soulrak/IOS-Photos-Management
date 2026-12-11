using IPhonePhotos.Core.Manifest;
using IPhonePhotos.Core.Organize;
using Xunit;

namespace IPhonePhotos.Tests;

public class PlaceFinderTests
{
    // Formato GeoNames (tabuladores): id, nombre, ascii, alternativos, lat, lon, clase, código, país…
    private static string Line(int id, string name, double lat, double lon, string code) =>
        string.Join('\t', id, name, name, "", lat.ToString(System.Globalization.CultureInfo.InvariantCulture),
            lon.ToString(System.Globalization.CultureInfo.InvariantCulture), "P", code, "ES");

    [Fact]
    public void Districts_are_skipped_so_the_city_is_named_not_the_neighbourhood()
    {
        using var sb = new Sandbox();
        var path = PlaceFinder.DataPath(sb.Dest);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllLines(path, new[]
        {
            Line(1, "Barcelona", 41.3888, 2.159, "PPLA"),
            Line(2, "Eixample", 41.3918, 2.1649, "PPLX"),   // más cerca de la foto, pero es un distrito
            Line(3, "Madrid", 40.4165, -3.7026, "PPLC"),
            "línea rota",
        });

        var finder = PlaceFinder.Load(sb.Dest)!;

        Assert.Equal("Barcelona", finder.Find(41.3920, 2.1650));
        Assert.Equal("Madrid", finder.Find(40.42, -3.70));
        Assert.Null(finder.Find(0, 0));
    }

    [Fact]
    public void Without_a_downloaded_list_the_one_inside_the_app_is_used()
    {
        using var sb = new Sandbox();
        Assert.Equal("Madrid", PlaceFinder.Load(sb.Dest)!.Find(40.42, -3.70));
    }
}
