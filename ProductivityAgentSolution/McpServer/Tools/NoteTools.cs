using System.ComponentModel;
using McpServer.Storage;
using ModelContextProtocol.Server;

namespace McpServer.Tools;

[McpServerToolType]
public class NoteTools
{
    [McpServerTool, Description("Saves a new note with a title and content body")]
    public string AddNote(
        [Description("Title of the note")] string title,
        [Description("Body/content of the note")] string content)
    {
        var note = new Note(
            Id: InMemoryStore.NextNoteId(),
            Title: title,
            Content: content,
            CreatedAt: DateTime.UtcNow);

        InMemoryStore.Notes.Add(note);
        return $"Note saved! ID: {note.Id}, Title: '{title}'";
    }

    [McpServerTool, Description("Retrieves all saved notes")]
    public string GetNotes()
    {
        if (InMemoryStore.Notes.Count == 0)
            return "No notes found.";

        var lines = InMemoryStore.Notes.Select(n =>
            $"[{n.Id}] {n.Title}\n  Created: {n.CreatedAt:g}\n  Content: {n.Content}");

        return $"Found {InMemoryStore.Notes.Count} note(s):\n\n" + string.Join("\n\n", lines);
    }

    [McpServerTool, Description("Searches notes by keyword in title or content")]
    public string SearchNotes(
        [Description("Keyword to search for")] string keyword)
    {
        var matches = InMemoryStore.Notes
            .Where(n => n.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                     || n.Content.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (matches.Count == 0)
            return $"No notes matching '{keyword}'.";

        return string.Join("\n", matches.Select(n => $"[{n.Id}] {n.Title}: {n.Content}"));
    }
}
