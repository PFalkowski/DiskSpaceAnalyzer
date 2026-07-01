namespace DiskSpaceAnalyzer.Ui;

/// <summary>Renders a fixed-width proportional bar like <c>[#######.......]</c>.</summary>
public static class SizeBar
{
    public static string Render(long value, long max, int width = 14)
    {
        if (width < 1) width = 1;
        var filled = 0;
        if (max > 0 && value > 0)
        {
            filled = (int)Math.Round((double)value / max * width);
            if (filled == 0) filled = 1;       // always show a sliver for a non-zero value
            if (filled > width) filled = width;
        }
        return "[" + new string('#', filled) + new string('.', width - filled) + "]";
    }
}
