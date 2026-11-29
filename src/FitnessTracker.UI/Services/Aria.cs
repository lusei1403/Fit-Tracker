namespace FitnessTracker.UI.Services;

public static class AriaHelpers
{
    /// <summary>
    /// ARIA state attributes need the literal strings "true"/"false"; Blazor would render a bool
    /// as an empty attribute (or drop it), which assistive tech reads as missing.
    /// </summary>
    public static string Aria(bool value) => value ? "true" : "false";
}
