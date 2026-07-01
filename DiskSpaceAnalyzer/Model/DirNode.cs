namespace DiskSpaceAnalyzer.Model;

/// <summary>
/// A directory in the scanned tree. Individual files are not stored as nodes (a full drive can
/// hold millions of them); only the aggregated file size is kept per directory. The navigator
/// enumerates a folder's immediate files on demand when the user drills into it.
/// </summary>
public sealed class DirNode
{
    public DirNode(string fullPath, string name, DirNode? parent)
    {
        FullPath = fullPath;
        Name = name;
        Parent = parent;
    }

    /// <summary>Absolute path, e.g. <c>C:\Users\John</c>.</summary>
    public string FullPath { get; }

    /// <summary>Display name (leaf). For the scan root this is the full root path.</summary>
    public string Name { get; }

    public DirNode? Parent { get; }

    /// <summary>Child directories, sorted descending by <see cref="TotalSize"/> after the scan.</summary>
    public List<DirNode> SubDirs { get; } = new();

    /// <summary>Sum of file lengths of files directly in this directory (non-recursive).</summary>
    public long OwnFilesSize { get; set; }

    /// <summary>Recursive size: own files plus every descendant folder and file.</summary>
    public long TotalSize { get; set; }

    /// <summary>True if this directory (or an item inside it) could not be fully read.</summary>
    public bool AccessDenied { get; set; }
}
