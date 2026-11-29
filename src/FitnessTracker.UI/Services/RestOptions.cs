namespace FitnessTracker.UI.Services;

/// <summary>Rest-time choices offered in pickers.</summary>
public static class RestOptions
{
    public static readonly int[] All = [30, 60, 90, 120, 150, 180, 240, 300];

    public static string Label(int seconds) => seconds switch
    {
        < 60 => $"{seconds} s",
        _ when seconds % 60 == 0 => $"{seconds / 60} min",
        _ => $"{seconds / 60}:{seconds % 60:00} min",
    };
}
