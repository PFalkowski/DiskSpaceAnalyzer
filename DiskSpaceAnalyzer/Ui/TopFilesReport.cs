using DiskSpaceAnalyzer.Scanning;
using Extensions.Standard;

namespace DiskSpaceAnalyzer.Ui;

/// <summary>Prints the biggest individual files, largest first. Shared by the CLI and the explorer.</summary>
public static class TopFilesReport
{
    public static void Print(IReadOnlyList<TopFile> files, int count, string scannedRoot)
    {
        var shown = Math.Min(Math.Max(count, 0), files.Count);
        Console.WriteLine($"Biggest {shown} file(s) under {scannedRoot}:");
        Console.WriteLine(new string('-', 78));

        if (files.Count == 0)
        {
            Console.WriteLine("  (no files found)");
            return;
        }

        var rankWidth = shown.ToString().Length;
        for (var i = 0; i < shown; i++)
            Console.WriteLine($"{(i + 1).ToString().PadLeft(rankWidth)}. {files[i].Size.AsMemory(),12}  {files[i].FullPath}");

        if (count > files.Count)
            Console.WriteLine($"({files.Count} is all that was tracked during the scan)");
    }
}
