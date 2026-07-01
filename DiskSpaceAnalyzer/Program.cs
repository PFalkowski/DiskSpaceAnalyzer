using System.Diagnostics;
using System.Text;
using DiskSpaceAnalyzer.Scanning;
using DiskSpaceAnalyzer.Ui;
using Extensions.Standard;

namespace DiskSpaceAnalyzer;

internal static class Program
{
    private const int DefaultTopFiles = 10;

    private static int Main(string[] args)
    {
        try { Console.OutputEncoding = Encoding.UTF8; } catch { /* redirected output */ }

        var parsed = ParseArgs(args);
        if (parsed.ShowHelp)
        {
            PrintUsage();
            return 0;
        }

        var root = ResolveRoot(parsed.Path);
        if (root is null)
        {
            PrintUsage();
            return 1;
        }

        Console.WriteLine($"Scanning {root}");
        Console.WriteLine("(walks the whole tree; a nearly-full drive can take a few minutes)\n");

        var progress = new ScanProgress();
        // Track enough files that the interactive "T" command stays useful, but at least what --top asked for.
        var topFiles = new TopFilesCollector(Math.Max(parsed.TopN, 100));
        using var cts = new CancellationTokenSource();
        var sw = Stopwatch.StartNew();
        var scanTask = Task.Run(() => DirectoryScanner.Scan(root, progress, topFiles, cts.Token), cts.Token);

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

        if (parsed.TopMode)
        {
            TopFilesReport.Print(topFiles.GetTopSorted(), parsed.TopN, root);
            return 0;
        }

        Console.WriteLine("Press Enter to explore the biggest folders...");
        Console.ReadLine();
        new TreeNavigator(tree, topFiles.GetTopSorted()).Run();
        return 0;
    }

    private sealed record ParsedArgs(string? Path, bool TopMode, int TopN, bool ShowHelp);

    private static ParsedArgs ParseArgs(string[] args)
    {
        string? path = null;
        var topMode = false;
        var topN = DefaultTopFiles;

        for (var i = 0; i < args.Length; i++)
        {
            var a = args[i];

            if (a is "-h" or "--help" or "/?" or "/help")
                return new ParsedArgs(null, false, topN, ShowHelp: true);

            if (a is "--top" or "-t" or "--biggest")
            {
                topMode = true;
                // Optional following number: "--top 20".
                if (i + 1 < args.Length && int.TryParse(args[i + 1], out var n))
                {
                    topN = n;
                    i++;
                }
            }
            else if (a.StartsWith("--top=", StringComparison.OrdinalIgnoreCase))
            {
                topMode = true;
                if (int.TryParse(a["--top=".Length..], out var n))
                    topN = n;
            }
            else if (path is null && !a.StartsWith('-'))
            {
                path = a;
            }
            // Unknown tokens are ignored.
        }

        if (topN < 1) topN = 1;
        return new ParsedArgs(path, topMode, topN, ShowHelp: false);
    }

    private static string? ResolveRoot(string? path)
    {
        if (path is not null)
        {
            if (Directory.Exists(path))
                return path;
            Console.WriteLine($"Path not found: {path}\n");
            return null;
        }

        // Default to the drive this tool is running from.
        return Path.GetPathRoot(Environment.CurrentDirectory) ?? "C:\\";
    }

    private static void PrintUsage()
    {
        Console.WriteLine("DiskSpaceAnalyzer - find what's eating your disk space.");
        Console.WriteLine();
        Console.WriteLine("Usage: DiskSpaceAnalyzer [path] [--top [N]]");
        Console.WriteLine();
        Console.WriteLine("  path        Folder or drive to scan (default: the current drive).");
        Console.WriteLine($"  --top [N]   Print the N biggest files (default {DefaultTopFiles}) and exit, instead of");
        Console.WriteLine("              opening the interactive explorer. Aliases: -t, --biggest.");
        Console.WriteLine("  -h, --help  Show this help.");
        Console.WriteLine();
        Console.WriteLine("In the interactive explorer, press T (or T<n>) to list the biggest files anytime.");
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
