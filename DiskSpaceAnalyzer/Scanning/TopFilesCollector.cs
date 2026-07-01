namespace DiskSpaceAnalyzer.Scanning;

/// <summary>A single file kept by <see cref="TopFilesCollector"/>.</summary>
public readonly record struct TopFile(string FullPath, long Size);

/// <summary>
/// Thread-safe collector that retains only the <c>capacity</c> largest files offered to it, so the
/// biggest-N files across a whole drive can be found in one scan pass without storing every file.
/// Backed by a min-heap (the smallest kept file sits on top for O(log n) eviction). A lock-free
/// threshold check rejects the overwhelming majority of files — the small ones — without locking.
/// </summary>
public sealed class TopFilesCollector
{
    private readonly int _capacity;
    private readonly object _gate = new();
    private readonly PriorityQueue<TopFile, long> _heap;   // min-heap keyed by size
    private long _threshold = long.MinValue;               // smallest kept size once full (monotonic non-decreasing)
    private volatile bool _full;

    public TopFilesCollector(int capacity)
    {
        _capacity = Math.Max(1, capacity);
        _heap = new PriorityQueue<TopFile, long>(_capacity + 1);
    }

    /// <summary>Offers a file; it is kept only if it ranks among the largest seen so far.</summary>
    public void Offer(string fullPath, long size)
    {
        // Fast path: once full, skip anything not larger than the smallest file we're keeping.
        // The threshold only ever rises, so a stale read can cost an extra lock but never drops a
        // file that belongs in the top N.
        if (_full && size <= Interlocked.Read(ref _threshold))
            return;

        lock (_gate)
        {
            if (_heap.Count < _capacity)
            {
                _heap.Enqueue(new TopFile(fullPath, size), size);
                if (_heap.Count == _capacity)
                {
                    Interlocked.Exchange(ref _threshold, _heap.Peek().Size);
                    _full = true;
                }
            }
            else if (size > _heap.Peek().Size)
            {
                _heap.Dequeue();
                _heap.Enqueue(new TopFile(fullPath, size), size);
                Interlocked.Exchange(ref _threshold, _heap.Peek().Size);
            }
        }
    }

    /// <summary>Returns the kept files ordered largest-first.</summary>
    public IReadOnlyList<TopFile> GetTopSorted()
    {
        lock (_gate)
        {
            return _heap.UnorderedItems
                .Select(static x => x.Element)
                .OrderByDescending(static f => f.Size)
                .ToList();
        }
    }
}
