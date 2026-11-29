using ApexCharts;

namespace FitnessTracker.UI.Charts;

/// <summary>Shared ApexCharts options so every chart uses the app's light/dark chart tokens.</summary>
public static class ChartStyle
{
    // Validated categorical slots (light / dark), see dataviz reference palette.
    public static string Series1(bool dark) => dark ? "#338ced" : "#257de0";
    public static string Series2(bool dark) => dark ? "#e76624" : "#f47230";

    public static ApexChartOptions<T> Base<T>(bool dark, params string[] colors) where T : class => new()
    {
        Chart = new Chart
        {
            Background = "transparent",
            ForeColor = dark ? "#9c9c9c" : "#666666",
            FontFamily = "system-ui, -apple-system, 'Segoe UI', Roboto, sans-serif",
            Toolbar = new Toolbar { Show = false },
            Zoom = new Zoom { Enabled = false },
            Animations = new Animations { Enabled = false },
        },
        Theme = new Theme { Mode = dark ? Mode.Dark : Mode.Light },
        Colors = colors.ToList(),
        Grid = new Grid
        {
            BorderColor = dark ? "#303030" : "#e7e7e7",
            StrokeDashArray = 0,
            Padding = new Padding { Left = 8, Right = 8 },
        },
        DataLabels = new DataLabels { Enabled = false },
        Legend = new Legend { Show = false },
        Tooltip = new Tooltip { Theme = dark ? Mode.Dark : Mode.Light },
    };
}
