using System.IO;

namespace MeshControl.Core;

/// <summary>
/// Dossiers de données de l'application.
///
/// La variable d'environnement MESHCONTROL_DATA_DIR les remplace tous par un
/// seul dossier : une instance lancée ainsi — captures d'écran de la
/// documentation, essais — a ses propres réglages, identifiants et journaux,
/// sans lire ni modifier ceux de l'utilisateur. Sans elle, rien ne change.
/// </summary>
public static class AppPaths
{
    public const string DataDirVariable = "MESHCONTROL_DATA_DIR";

    private static string? Override
    {
        get
        {
            var value = Environment.GetEnvironmentVariable(DataDirVariable);
            return string.IsNullOrWhiteSpace(value) ? null : Path.GetFullPath(value);
        }
    }

    /// <summary>Données itinérantes : %APPDATA%\Mesh Control (réglages Windows).</summary>
    public static string Roaming => Override ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Mesh Control");

    /// <summary>
    /// Données locales : %LOCALAPPDATA%\Mesh Control sous Windows,
    /// ~/Library/Application Support/Mesh Control sous macOS (journaux, réglages Mac).
    /// </summary>
    public static string Local => Override ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Mesh Control");
}
