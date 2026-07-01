using System.Security;
using DiskSpaceAnalyzer.Model;

namespace DiskSpaceAnalyzer.Scanning;

/// <summary>
/// Walks a directory tree and builds a <see cref="DirNode"/> tree with recursive sizes.
/// Robust to access-denied folders and to reparse points (junctions/symlinks), which are counted
/// as zero-size nodes and never recursed into (this avoids infinite loops and double-counting
/// mounted volumes). All I/O errors are swallowed and flagged on the node rather than thrown.
/// </summary>
public static class DirectoryScanner
{
    /// <summary>Scans <paramref name="rootPath"/> and returns the populated, size-sorted root node.</summary>
    /// <param name="topFiles">Optional collector that records the largest individual files seen.</param>
    public static DirNode Scan(string rootPath, ScanProgress progress, TopFilesCollector? topFiles = null,
        CancellationToken ct = default)
    {
        var full = Path.GetFullPath(rootPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                   + Path.DirectorySeparatorChar;
        var root = new DirNode(full, full, parent: null);
        var rootInfo = new DirectoryInfo(full);
        progress.AddDirectory();

        // Read the root's own files and immediate subdirectories.
        var subDirInfos = new List<DirectoryInfo>();
        ScanImmediate(rootInfo, root, subDirInfos, progress, topFiles);

        // Parallelise across the root's big subtrees (Users, Windows, Program Files, ...).
        var children = new DirNode[subDirInfos.Count];
        var options = new ParallelOptions { CancellationToken = ct, MaxDegreeOfParallelism = Environment.ProcessorCount };
        Parallel.For(0, subDirInfos.Count, options, i =>
        {
            children[i] = ScanRecursive(subDirInfos[i], root, progress, topFiles, ct);
        });

        long total = root.OwnFilesSize;
        foreach (var child in children)
        {
            root.SubDirs.Add(child);
            total += child.TotalSize;
        }
        root.TotalSize = total;

        SortDescending(root);
        return root;
    }

    private static DirNode ScanRecursive(DirectoryInfo dirInfo, DirNode parent, ScanProgress progress,
        TopFilesCollector? topFiles, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var node = new DirNode(dirInfo.FullName, dirInfo.Name, parent);
        progress.AddDirectory();

        // Skip junctions/symlinks: don't recurse (avoids loops and double-counting).
        if ((dirInfo.Attributes & FileAttributes.ReparsePoint) != 0)
            return node;

        var subDirInfos = new List<DirectoryInfo>();
        ScanImmediate(dirInfo, node, subDirInfos, progress, topFiles);

        long total = node.OwnFilesSize;
        foreach (var sub in subDirInfos)
        {
            var childNode = ScanRecursive(sub, node, progress, topFiles, ct);
            node.SubDirs.Add(childNode);
            total += childNode.TotalSize;
        }
        node.TotalSize = total;
        return node;
    }

    /// <summary>
    /// Reads the immediate files of <paramref name="dirInfo"/> (summing their lengths into
    /// <paramref name="node"/>) and collects its immediate subdirectories into
    /// <paramref name="subDirInfos"/>. Any I/O failure flags the node and stops that folder early.
    /// </summary>
    private static void ScanImmediate(DirectoryInfo dirInfo, DirNode node, List<DirectoryInfo> subDirInfos,
        ScanProgress progress, TopFilesCollector? topFiles)
    {
        IEnumerator<FileSystemInfo> e;
        try
        {
            e = dirInfo.EnumerateFileSystemInfos().GetEnumerator();
        }
        catch (Exception ex) when (IsIoError(ex))
        {
            node.AccessDenied = true;
            return;
        }

        using (e)
        {
            while (true)
            {
                FileSystemInfo entry;
                try
                {
                    // MoveNext can throw mid-iteration (e.g. a subfolder we can't read).
                    if (!e.MoveNext()) break;
                    entry = e.Current;
                }
                catch (Exception ex) when (IsIoError(ex))
                {
                    node.AccessDenied = true;
                    break;
                }

                if (entry is DirectoryInfo sub)
                {
                    subDirInfos.Add(sub);
                }
                else if (entry is FileInfo file)
                {
                    long length;
                    try
                    {
                        length = file.Length;
                    }
                    catch (Exception ex) when (IsIoError(ex))
                    {
                        node.AccessDenied = true;
                        continue;
                    }
                    node.OwnFilesSize += length;
                    progress.AddFile(length);
                    topFiles?.Offer(file.FullName, length);
                }
            }
        }
    }

    private static bool IsIoError(Exception ex) =>
        ex is UnauthorizedAccessException or IOException or SecurityException;

    private static void SortDescending(DirNode node)
    {
        node.SubDirs.Sort(static (a, b) => b.TotalSize.CompareTo(a.TotalSize));
        foreach (var child in node.SubDirs)
            SortDescending(child);
    }
}
