using IPhonePhotos.Core;
using IPhonePhotos.Core.Organize;
using Xunit;

namespace IPhonePhotos.Tests;

public class UndoJournalTests
{
    [Fact]
    public void Undo_puts_the_last_cleanup_back_without_overwriting_and_forgets_it()
    {
        using var sb = new Sandbox();
        var root = sb.Dest;
        Directory.CreateDirectory(Path.Combine(root, "2024"));
        File.WriteAllText(Path.Combine(root, "2024", "a.jpg"), "uno");
        File.WriteAllText(Path.Combine(root, "2024", "b.jpg"), "dos");
        var log = new ActivityLog();

        var plan = new MovePlan();
        plan.Items.Add(new MoveItem(Path.Combine("2024", "a.jpg"), Path.Combine("_Descartadas", "2024", "a.jpg"), 3));
        plan.Items.Add(new MoveItem(Path.Combine("2024", "b.jpg"), Path.Combine("_Descartadas", "2024", "b.jpg"), 3));
        var moved = FileMover.Apply(root, null, plan, log, null, default);
        UndoJournal.Record(root, "Fotos descartadas", moved);
        Assert.Equal("Fotos descartadas", UndoJournal.Last(root)!.Label);

        Directory.CreateDirectory(Path.Combine(root, "2024")); // la carpeta vacía se quitó al mover
        File.WriteAllText(Path.Combine(root, "2024", "a.jpg"), "otra foto con el mismo nombre"); // el sitio original se ocupa mientras tanto
        var undone = UndoJournal.UndoLast(root, null, log)!;

        Assert.Equal(2, undone.Moved);
        Assert.Equal("dos", File.ReadAllText(Path.Combine(root, "2024", "b.jpg")));
        Assert.Equal("otra foto con el mismo nombre", File.ReadAllText(Path.Combine(root, "2024", "a.jpg"))); // no se pisó
        Assert.True(File.Exists(Path.Combine(root, "2024", "a (2).jpg")));                                       // vuelve con otro nombre
        Assert.Null(UndoJournal.Last(root));
        Assert.Null(UndoJournal.UndoLast(root, null, log));
    }
}
