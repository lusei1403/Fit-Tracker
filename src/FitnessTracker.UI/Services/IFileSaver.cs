namespace FitnessTracker.UI.Services;

/// <summary>
/// Saves a text file for the user. Platform specific: the browser host triggers a download,
/// a MAUI host would use the native share/save sheet.
/// </summary>
public interface IFileSaver
{
    Task SaveTextAsync(string fileName, string content, string contentType);
}
