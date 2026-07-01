using DiskSpaceAnalyzer.Model;
using DiskSpaceAnalyzer.Platform;
using DiskSpaceAnalyzer.Scanning;
using Extensions.Standard;

namespace DiskSpaceAnalyzer.Ui;

/// <summary>
/// Read-only interactive drill-down over the scanned tree. Shows the biggest folders and files in
/// the current directory, lets the user enter a folder, step back up, and reveal items in Explorer.
/// </summary>
public sealed class TreeNavigator
{
    private const int MaxRows = 30;
    private const int Divider = 78;

    private const int DefaultTopFiles = 10;

    private readonly DirNode _root;
    private readonly DriveInfo? _drive;
    private readonly IReadOnlyList<TopFile> _topFiles;

    public TreeNavigator(DirNode root, IReadOnlyList<TopFile> topFiles)
    {
        _root = root;
        _topFiles = topFiles;
        try { _drive = new DriveInfo(Path.GetPathRoot(root.FullPath) ?? "C:\\"); }
        catch { _drive = null; }
    }

    private enum RowKind { Directory, File }

    private sealed record Row(RowKind Kind, string Name, long Size, string FullPath, bool AccessDenied, DirNode? Node);

    public void Run()
    {
        var current = _root;
        while (true)
        {
            var rows = BuildRows(current, out var hiddenCount);
            Render(current, rows, hiddenCount);

            Console.Write("\n> ");
            var input = Console.ReadLine()?.Trim();
            if (input is null) return;                       // EOF (redirected/closed input)
            if (input.Length == 0 || input.Equals("q", StringComparison.OrdinalIgnoreCase))
                return;

            if (input.Equals("u", StringComparison.OrdinalIgnoreCase))
            {
                current = current.Parent ?? current;
                continue;
            }

            // O / O<n>  -> reveal in Explorer (folder itself, or a specific row).
            if (input.StartsWith("o", StringComparison.OrdinalIgnoreCase))
            {
                var rest = input[1..].Trim();
                if (rest.Length == 0)
                {
                    ExplorerLauncher.OpenFolder(current.FullPath);
                }
                else if (int.TryParse(rest, out var oi) && oi >= 1 && oi <= rows.Count)
                {
                    ExplorerLauncher.Reveal(rows[oi - 1].FullPath);
                }
                else
                {
                    Warn($"'{input}': type O to open this folder, or O followed by a row number (e.g. O3).");
                }
                continue;
            }

            // T / T<n>  -> list the biggest files across the whole scanned root.
            if (input.StartsWith("t", StringComparison.OrdinalIgnoreCase))
            {
                var rest = input[1..].Trim();
                var n = DefaultTopFiles;
                if (rest.Length > 0 && (!int.TryParse(rest, out n) || n < 1))
                {
                    Warn($"'{input}': type T, or T followed by a count (e.g. T20).");
                    continue;
                }
                TryClear();
                TopFilesReport.Print(_topFiles, n, _root.FullPath);
                Pause();
                continue;
            }

            // <n> -> drill into a folder, or show a file's details.
            if (int.TryParse(input, out var idx) && idx >= 1 && idx <= rows.Count)
            {
                var row = rows[idx - 1];
                if (row is { Kind: RowKind.Directory, Node: not null })
                {
                    current = row.Node;
                }
                else
                {
                    Console.WriteLine($"\n  File: {row.FullPath}");
                    Console.WriteLine($"  Size: {row.Size.AsMemory()}");
                    Console.WriteLine($"  (press O{idx} to reveal it in Explorer)");
                    Pause();
                }
                continue;
            }

            Warn($"'{input}' not recognised. Use a row number, U (up), O / O<n> (reveal), or Q (quit).");
        }
    }

    /// <summary>
    /// Builds the display rows for a directory: its child folders (from the scan) merged with its
    /// immediate files (enumerated live for this one folder), sorted by size, capped at
    /// <see cref="MaxRows"/>. <paramref name="hiddenCount"/> reports how many were trimmed.
    /// </summary>
    private static List<Row> BuildRows(DirNode dir, out int hiddenCount)
    {
        var rows = new List<Row>(dir.SubDirs.Count + 8);
        foreach (var sub in dir.SubDirs)
            rows.Add(new Row(RowKind.Directory, sub.Name, sub.TotalSize, sub.FullPath, sub.AccessDenied, sub));

        try
        {
            foreach (var file in new DirectoryInfo(dir.FullPath).EnumerateFiles())
            {
                long size;
                try { size = file.Length; }
                catch { continue; }
                rows.Add(new Row(RowKind.File, file.Name, size, file.FullName, false, null));
            }
        }
        catch { /* folder became unreadable since the scan; show what we have */ }

        rows.Sort(static (a, b) => b.Size.CompareTo(a.Size));

        hiddenCount = Math.Max(0, rows.Count - MaxRows);
        if (hiddenCount > 0)
            rows = rows.GetRange(0, MaxRows);
        return rows;
    }

    private void Render(DirNode current, List<Row> rows, int hiddenCount)
    {
        TryClear();

        if (_drive is not null)
        {
            try
            {
                var total = _drive.TotalSize;
                var free = _drive.TotalFreeSpace;
                Console.WriteLine($"Drive {_drive.Name}  used {(total - free).AsMemory()} of {total.AsMemory()}  ({free.AsMemory()} free)");
            }
            catch { /* drive info unavailable (e.g. network path) */ }
        }

        Console.WriteLine(new string('=', Divider));
        Console.WriteLine(current.FullPath);
        Console.WriteLine($"folder total: {current.TotalSize.AsMemory()}"
                          + (current.AccessDenied ? "   (some items here were unreadable)" : ""));
        Console.WriteLine(new string('-', Divider));

        if (rows.Count == 0)
        {
            Console.WriteLine("  (empty or unreadable)");
        }
        else
        {
            long max = rows[0].Size;
            for (var i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                var tag = r.Kind == RowKind.Directory ? "DIR " : "FILE";
                var flag = r.AccessDenied ? " !" : "";
                Console.WriteLine($"{i + 1,3}. {SizeBar.Render(r.Size, max)} {r.Size.AsMemory(),12}  [{tag}] {r.Name}{flag}");
            }
            if (hiddenCount > 0)
                Console.WriteLine($"     ... (+{hiddenCount} smaller item(s) not shown)");
        }

        Console.WriteLine(new string('-', Divider));
        Console.WriteLine("commands:  <#> open   U up   O / O<#> reveal   T biggest files   Q quit");
    }

    private static void TryClear()
    {
        try { Console.Clear(); }
        catch { Console.WriteLine(); }   // no real console (redirected output) — just space it out
    }

    private static void Warn(string message)
    {
        Console.WriteLine("  " + message);
        Pause();
    }

    private static void Pause()
    {
        Console.Write("  press Enter to continue...");
        Console.ReadLine();
    }
}
