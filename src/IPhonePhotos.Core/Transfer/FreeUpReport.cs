using System.Globalization;
using System.Text;
using IPhonePhotos.Core.Manifest;
using IPhonePhotos.Core.Models;

namespace IPhonePhotos.Core.Transfer;

/// <summary>
/// «Qué puedes liberar en el iPhone»: lo que está copiado y comparado byte a byte con el original (verificación a fondo) y
/// sigue intacto en el PC. NO borra nada: solo lo cuenta y lo lista para que lo borres tú, a mano, desde la app Fotos.
/// </summary>
public sealed record FreeUpReport(int Files, long Bytes, IReadOnlyList<string> ByMonth, string ListText)
{
    private static readonly CultureInfo Es = new("es-ES");

    public static FreeUpReport Build(string root)
    {
        var rows = new List<(DateTime When, string Name, long Size)>();
        using (var store = ManifestStore.Open(root))
            foreach (var r in store.All())
            {
                if (r.State != FileState.Verified || !r.VerifiedDeep || r.LocalRelativePath == null) continue;
                var local = Path.Combine(root, r.LocalRelativePath);
                if (!File.Exists(local) || new FileInfo(local).Length != r.Size) continue; // movido, borrado o cambiado: ya no cuenta
                rows.Add((r.Modified ?? r.DownloadedAtUtc?.ToLocalTime() ?? File.GetLastWriteTime(local), r.RelativePath, r.Size));
            }

        var months = rows.GroupBy(x => new DateTime(x.When.Year, x.When.Month, 1)).OrderBy(g => g.Key)
            .Select(g => $"{g.Key.ToString("MMMM 'de' yyyy", Es)}: {g.Count():N0} archivos ({Format.Bytes(g.Sum(x => x.Size))})").ToList();
        var sb = new StringBuilder();
        sb.AppendLine("Archivos del iPhone ya copiados y comprobados a fondo. Esta app NO los borra: si quieres liberar espacio, hazlo tú desde la app Fotos.");
        sb.AppendLine("Ojo: si usas «Fotos de iCloud», borrar en el iPhone las borra también en iCloud y en tus otros dispositivos.");
        sb.AppendLine();
        foreach (var g in rows.GroupBy(x => new DateTime(x.When.Year, x.When.Month, 1)).OrderBy(g => g.Key))
        {
            sb.AppendLine(g.Key.ToString("MMMM 'de' yyyy", Es));
            foreach (var x in g.OrderBy(x => x.When)) sb.AppendLine("  " + x.Name);
        }
        return new FreeUpReport(rows.Count, rows.Sum(x => x.Size), months, sb.ToString());
    }

    public string Summary => Files == 0
        ? "Todavía no hay nada comprobado a fondo. Usa «Verificar copias» con «a fondo» (relee también el iPhone) y vuelve aquí."
        : $"{Files:N0} archivos ({Format.Bytes(Bytes)}) están copiados y comprobados a fondo contra el iPhone. Puedes borrarlos tú desde la app Fotos del teléfono; esta app no borra nada.";
}
