using DiskSpaceAnalyzer.Ui;

namespace DiskSpaceAnalyzer.Tests;

public class SizeBarTests
{
    [Fact]
    public void Zero_value_renders_all_empty()
        => Assert.Equal("[..............]", SizeBar.Render(0, 100));

    [Fact]
    public void Full_value_renders_all_filled()
        => Assert.Equal("[##############]", SizeBar.Render(100, 100));

    [Fact]
    public void Half_value_fills_half()
        => Assert.Equal("[#####.....]", SizeBar.Render(50, 100, width: 10));

    [Fact]
    public void Tiny_nonzero_value_shows_at_least_one_tick()
        => Assert.Equal("[#.............]", SizeBar.Render(1, 1_000_000));

    [Fact]
    public void Value_larger_than_max_is_clamped_to_full()
        => Assert.Equal("[##############]", SizeBar.Render(999, 100));

    [Fact]
    public void Width_below_one_is_coerced_to_one()
        => Assert.Equal("[#]", SizeBar.Render(1, 100, width: 0));

    [Fact]
    public void Zero_max_does_not_divide_by_zero()
        => Assert.Equal("[..............]", SizeBar.Render(0, 0));
}
