using ApexCharts;

namespace FitnessTracker.UI.Charts;

/// <summary>Shared ApexCharts options so every chart uses the "Eisen" chart tokens.</summary>
public static class ChartStyle
{
    /// <summary>Single-series charts: the accent (lime on dark, olive on light for 3:1 contrast).</summary>
    public static string Accent(bool dark) => dark ? "#C8F031" : "#4F7A00";

    // Two-series charts use the validated colour-blind-safe pair (lime fails the lightness band).
    public static string Series1(bool dark) => dark ? "#338ced" : "#257de0";
    public static string Series2(bool dark) => dark ? "#e76624" : "#f47230";

    public static string Surface(bool dark) => dark ? "#1A1C17" : "#FFFFFF";

    public static ApexChartOptions<T> Base<T>(bool dark, params string[] colors) where T : class => new()
    {
        Chart = new Chart
        {
            Background = "transparent",
            ForeColor = dark ? "#9A9E92" : "#575B50",
            FontFamily = "Inter, system-ui, sans-serif",
            Toolbar = new Toolbar { Show = false },
            Zoom = new Zoom { Enabled = false },
            Animations = new Animations { Enabled = true, Speed = 350, AnimateGradually = new AnimateGradually { Enabled = false } },
        },
        Theme = new Theme { Mode = dark ? Mode.Dark : Mode.Light },
        Colors = colors.ToList(),
        Grid = new Grid
        {
            BorderColor = dark ? "#2C2F27" : "#E3E5DC",
            StrokeDashArray = 0,
            Padding = new Padding { Left = 8, Right = 8 },
        },
        DataLabels = new DataLabels { Enabled = false },
        Legend = new Legend { Show = false },
        Tooltip = new Tooltip { Theme = dark ? Mode.Dark : Mode.Light },
    };
}
