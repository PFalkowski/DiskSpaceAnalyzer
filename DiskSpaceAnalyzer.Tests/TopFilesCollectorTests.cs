using DiskSpaceAnalyzer.Scanning;

namespace DiskSpaceAnalyzer.Tests;

public class TopFilesCollectorTests
{
    [Fact]
    public void Keeps_only_the_largest_up_to_capacity_ordered_desc()
    {
        var c = new TopFilesCollector(3);
        c.Offer("a", 10);
        c.Offer("b", 50);
        c.Offer("c", 30);
        c.Offer("d", 5);
        c.Offer("e", 40);

        var top = c.GetTopSorted();

        Assert.Equal(new long[] { 50, 40, 30 }, top.Select(f => f.Size).ToArray());
        Assert.Equal(new[] { "b", "e", "c" }, top.Select(f => f.FullPath).ToArray());
    }

    [Fact]
    public void Returns_all_when_fewer_than_capacity()
    {
        var c = new TopFilesCollector(10);
        c.Offer("a", 3);
        c.Offer("b", 1);

        Assert.Equal(new long[] { 3, 1 }, c.GetTopSorted().Select(f => f.Size).ToArray());
    }

    [Fact]
    public void Empty_when_nothing_offered()
        => Assert.Empty(new TopFilesCollector(5).GetTopSorted());

    [Fact]
    public void Finds_global_top_under_concurrency()
    {
        var c = new TopFilesCollector(5);

        Parallel.For(0, 10_000, i => c.Offer("f" + i, i));

        Assert.Equal(new long[] { 9999, 9998, 9997, 9996, 9995 },
            c.GetTopSorted().Select(f => f.Size).ToArray());
    }
}
