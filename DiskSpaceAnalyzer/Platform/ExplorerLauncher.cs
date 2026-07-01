using System.Diagnostics;

namespace DiskSpaceAnalyzer.Platform;

/// <summary>
/// Opens Windows Explorer to reveal a file or folder. This is the tool's only side effect —
/// it never modifies, moves, or deletes anything.
/// </summary>
public static class ExplorerLauncher
{
    /// <summary>Opens the folder itself in a new Explorer window.</summary>
    public static void OpenFolder(string path) => Start($"\"{path}\"");

    /// <summary>Opens Explorer with the item (file or folder) selected and highlighted.</summary>
    public static void Reveal(string path) => Start($"/select,\"{path}\"");

    private static void Start(string arguments)
    {
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", arguments) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"  Could not open Explorer: {ex.Message}");
        }
    }
}
