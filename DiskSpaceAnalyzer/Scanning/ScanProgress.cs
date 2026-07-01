namespace DiskSpaceAnalyzer.Scanning;

/// <summary>Thread-safe counters updated during a parallel scan and read by the progress display.</summary>
public sealed class ScanProgress
{
    private long _files;
    private long _directories;
    private long _bytes;

    public long Files => Interlocked.Read(ref _files);
    public long Directories => Interlocked.Read(ref _directories);
    public long Bytes => Interlocked.Read(ref _bytes);

    public void AddFile(long length)
    {
        Interlocked.Increment(ref _files);
        Interlocked.Add(ref _bytes, length);
    }

    public void AddDirectory() => Interlocked.Increment(ref _directories);
}
