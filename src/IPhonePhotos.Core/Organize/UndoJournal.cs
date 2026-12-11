using System.Text.Json;
using IPhonePhotos.Core.Manifest;

namespace IPhonePhotos.Core.Organize;

public sealed record UndoEntry(string Label, DateTime When, List<MoveItem> Moves);

/// <summary>
/// Diario de las limpiezas (repetidas apartadas, capturas descartadas) para poder deshacer la última de un clic: mueve los
/// archivos de vuelta a donde estaban. Nunca borra nada y nunca sobrescribe (si el sitio original está ocupado, el archivo
/// vuelve con otro nombre). Se guarda en .iphotos/deshacer.json y conserva las últimas 20.
/// </summary>
public static class UndoJournal
{
    private const int Keep = 20;
    private static string PathOf(string root) => Path.Combine(ManifestStore.MetaFolder(root), "deshacer.json");

    public static List<UndoEntry> Read(string root)
    {
        try { return JsonSerializer.Deserialize<List<UndoEntry>>(File.ReadAllText(PathOf(root))) ?? new(); }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { return new(); }
    }

    private static void Write(string root, List<UndoEntry> entries)
    {
        try
        {
            Directory.CreateDirectory(ManifestStore.MetaFolder(root));
            File.WriteAllText(PathOf(root), JsonSerializer.Serialize(entries.TakeLast(Keep).ToList()));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* sin diario no se pierde nada: solo no se podrá deshacer */ }
    }

    /// <summary>Anota lo que acaba de moverse una limpieza. No hace nada si no se movió ningún archivo.</summary>
    public static void Record(string root, string label, MoveResult result)
    {
        if (result.Done.Count == 0) return;
        var entries = Read(root);
        entries.Add(new UndoEntry(label, DateTime.Now, result.Done.ToList()));
        Write(root, entries);
    }

    public static UndoEntry? Last(string root) => Read(root).LastOrDefault();

    /// <summary>Devuelve a su sitio los archivos de la última limpieza. Null si no hay nada que deshacer.</summary>
    public static MoveResult? UndoLast(string root, ManifestStore? store, ActivityLog log, CancellationToken ct = default)
    {
        var entries = Read(root);
        var last = entries.LastOrDefault();
        if (last == null) return null;

        var plan = new MovePlan();
        foreach (var m in last.Moves)
            if (File.Exists(Path.Combine(root, m.To))) plan.Items.Add(new MoveItem(m.To, m.From, m.Size));
            else plan.Notes.Add($"{m.To} ya no está (¿lo moviste o borraste tú?): se deja como está.");
        var result = FileMover.Apply(root, store, plan, log, null, ct);
        // La entrada se quita aunque falte algún archivo: lo que no está ya no se puede devolver.
        entries.RemoveAt(entries.Count - 1);
        Write(root, entries);
        return result;
    }
}
