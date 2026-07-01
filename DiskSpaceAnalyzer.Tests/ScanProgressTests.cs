using DiskSpaceAnalyzer.Scanning;

namespace DiskSpaceAnalyzer.Tests;

public class ScanProgressTests
{
    [Fact]
    public void Counts_files_bytes_and_directories()
    {
        var p = new ScanProgress();
        p.AddDirectory();
        p.AddFile(100);
        p.AddFile(250);

        Assert.Equal(1, p.Directories);
        Assert.Equal(2, p.Files);
        Assert.Equal(350, p.Bytes);
    }

    [Fact]
    public void Is_safe_under_concurrent_updates()
    {
        var p = new ScanProgress();

        Parallel.For(0, 10_000, _ =>
        {
            p.AddFile(1);
            p.AddDirectory();
        });

        Assert.Equal(10_000, p.Files);
        Assert.Equal(10_000, p.Directories);
        Assert.Equal(10_000, p.Bytes);
    }
}
