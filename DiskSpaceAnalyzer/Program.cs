using System.Diagnostics;
using System.Text;
using DiskSpaceAnalyzer.Scanning;
using DiskSpaceAnalyzer.Ui;
using Extensions.Standard;

namespace DiskSpaceAnalyzer;

internal static class Program
{
    private static int Main(string[] args)
    {
        try { Console.OutputEncoding = Encoding.UTF8; } catch { /* redirected output */ }

        var root = ResolveRoot(args);
        if (root is null)
        {
            Console.WriteLine("Usage: DiskSpaceAnalyzer [path]   (defaults to the current drive)");
            return 1;
        }

        Console.WriteLine($"Scanning {root}");
        Console.WriteLine("(walks the whole tree; a nearly-full drive can take a few minutes)\n");

        var progress = new ScanProgress();
        using var cts = new CancellationTokenSource();
        var sw = Stopwatch.StartNew();
        var scanTask = Task.Run(() => DirectoryScanner.Scan(root, progress, cts.Token), cts.Token);

        // Live progress line, refreshed ~4x/sec until the scan finishes.
        while (!scanTask.IsCompleted)
        {
            PrintProgress(progress, sw.Elapsed);
            Thread.Sleep(250);
        }
        sw.Stop();
        ClearLine();

        if (scanTask.IsFaulted)
        {
            Console.WriteLine("Scan failed: " + (scanTask.Exception?.GetBaseException().Message ?? "unknown error"));
            return 1;
        }

        var tree = scanTask.Result;
        Console.WriteLine($"Done in {sw.Elapsed.AsTime()} — {progress.Files:N0} files in {progress.Directories:N0} folders, "
                          + $"{tree.TotalSize.AsMemory()} total.\n");
        Console.WriteLine("Press Enter to explore the biggest folders...");
        Console.ReadLine();

        new TreeNavigator(tree).Run();
        return 0;
    }

    private static string? ResolveRoot(string[] args)
    {
        if (args.Length > 0)
        {
            var candidate = args[0];
            if (Directory.Exists(candidate))
                return candidate;
            Console.WriteLine($"Path not found: {candidate}");
            return null;
        }

        // Default to the drive this tool is running from.
        return Path.GetPathRoot(Environment.CurrentDirectory) ?? "C:\\";
    }

    private static void PrintProgress(ScanProgress p, TimeSpan elapsed)
    {
        ClearLine();
        Console.Write($"Scanning… {p.Files:N0} files in {p.Directories:N0} folders — "
                      + $"{p.Bytes.AsMemory()} so far ({elapsed:hh\\:mm\\:ss})");
    }

    private static void ClearLine()
    {
        try
        {
            var width = Math.Max(1, Console.WindowWidth - 1);
            Console.Write('\r' + new string(' ', width) + '\r');
        }
        catch
        {
            Console.Write('\r');
        }
    }
}
