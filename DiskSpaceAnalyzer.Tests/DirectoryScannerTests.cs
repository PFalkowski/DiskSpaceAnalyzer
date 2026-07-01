using DiskSpaceAnalyzer.Scanning;

namespace DiskSpaceAnalyzer.Tests;

public sealed class DirectoryScannerTests : IDisposable
{
    private readonly string _root;

    public DirectoryScannerTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "dsa-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); }
        catch { /* best-effort cleanup */ }
    }

    private void WriteFile(string relativePath, int bytes)
    {
        var full = Path.Combine(_root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllBytes(full, new byte[bytes]);
    }

    [Fact]
    public void Sums_sizes_recursively()
    {
        WriteFile("a.bin", 1000);
        WriteFile(Path.Combine("sub1", "b.bin"), 2000);
        WriteFile(Path.Combine("sub1", "sub2", "c.bin"), 500);

        var root = DirectoryScanner.Scan(_root, new ScanProgress());

        Assert.Equal(3500, root.TotalSize);
        Assert.Equal(1000, root.OwnFilesSize);

        var sub1 = Assert.Single(root.SubDirs);
        Assert.Equal("sub1", sub1.Name);
        Assert.Equal(2500, sub1.TotalSize);
        Assert.Equal(2000, sub1.OwnFilesSize);

        var sub2 = Assert.Single(sub1.SubDirs);
        Assert.Equal(500, sub2.TotalSize);
    }

    [Fact]
    public void Reports_progress_totals()
    {
        WriteFile("a.bin", 1000);
        WriteFile(Path.Combine("sub1", "b.bin"), 2000);

        var progress = new ScanProgress();
        DirectoryScanner.Scan(_root, progress);

        Assert.Equal(2, progress.Files);
        Assert.Equal(2, progress.Directories);   // root + sub1
        Assert.Equal(3000, progress.Bytes);
    }

    [Fact]
    public void Sorts_children_descending_by_size()
    {
        WriteFile(Path.Combine("small", "s.bin"), 10);
        WriteFile(Path.Combine("big", "b.bin"), 9000);
        WriteFile(Path.Combine("medium", "m.bin"), 500);

        var root = DirectoryScanner.Scan(_root, new ScanProgress());

        Assert.Equal(new[] { "big", "medium", "small" }, root.SubDirs.Select(d => d.Name).ToArray());
    }

    [Fact]
    public void Empty_directory_has_zero_size()
    {
        var root = DirectoryScanner.Scan(_root, new ScanProgress());

        Assert.Equal(0, root.TotalSize);
        Assert.Empty(root.SubDirs);
    }

    [Fact]
    public void Sets_parent_links()
    {
        WriteFile(Path.Combine("sub1", "b.bin"), 100);

        var root = DirectoryScanner.Scan(_root, new ScanProgress());

        var sub1 = Assert.Single(root.SubDirs);
        Assert.Same(root, sub1.Parent);
        Assert.Null(root.Parent);
    }

    [Fact]
    public void Populates_top_files_collector_across_subdirectories()
    {
        WriteFile("a.bin", 100);
        WriteFile(Path.Combine("sub", "big.bin"), 5000);
        WriteFile(Path.Combine("sub", "mid.bin"), 800);

        var top = new TopFilesCollector(2);
        DirectoryScanner.Scan(_root, new ScanProgress(), top);

        var result = top.GetTopSorted();
        Assert.Equal(2, result.Count);
        Assert.Equal(5000, result[0].Size);
        Assert.EndsWith("big.bin", result[0].FullPath);
        Assert.Equal(800, result[1].Size);
    }
}
