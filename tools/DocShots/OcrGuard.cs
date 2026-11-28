using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage;

namespace MeshControl.DocShots;

/// <summary>
/// Garde-fou d'anonymisation : lit le texte de chaque capture avec l'OCR de
/// Windows et refuse l'image si un texte interdit y apparaît.
///
/// La liste interdite n'est jamais versionnée ni affichée. Elle réunit :
/// - le nom de la session Windows et celui de ce poste ;
/// - l'adresse du vrai serveur et le compte enregistrés dans les réglages de
///   l'utilisateur (%APPDATA%\Mesh Control\settings.json), s'ils existent ;
/// - les lignes du fichier local .scratch/forbidden.txt (noms de machines
///   réelles, de clients…), à compléter librement.
/// </summary>
internal sealed class OcrGuard
{
    private readonly List<string> _terms;
    private readonly OcrEngine _engine;

    public int TermCount => _terms.Count;

    public OcrGuard(string repoRoot)
    {
        _engine = OcrEngine.TryCreateFromUserProfileLanguages()
                  ?? throw new InvalidOperationException("OCR Windows indisponible sur ce poste.");

        var terms = new List<string> { Environment.UserName, Environment.MachineName };

        var realSettings = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Mesh Control", "settings.json");
        if (File.Exists(realSettings))
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(realSettings));
                if (doc.RootElement.TryGetProperty("Host", out var host) && host.GetString() is { Length: > 0 } h)
                {
                    var name = h.Split(':')[0];
                    terms.Add(name);
                    terms.Add(name.Split('.')[0]);
                }
                if (doc.RootElement.TryGetProperty("Username", out var user) && user.GetString() is { Length: > 0 } u)
                    terms.Add(u);
            }
            catch (JsonException) { }
        }

        var local = Path.Combine(repoRoot, ".scratch", "forbidden.txt");
        if (File.Exists(local)) terms.AddRange(File.ReadAllLines(local));

        _terms = terms.Select(Normalize).Where(t => t.Length >= 4).Distinct().ToList();
    }

    private static string Normalize(string s) => new string(s.Where(c => !char.IsWhiteSpace(c)).ToArray()).ToLowerInvariant();

    /// <summary>Nombre de textes interdits trouvés dans l'image (0 : image acceptée).</summary>
    public async Task<int> CheckAsync(string imagePath)
    {
        var file = await StorageFile.GetFileFromPathAsync(Path.GetFullPath(imagePath));
        using var stream = await file.OpenAsync(FileAccessMode.Read);
        var decoder = await BitmapDecoder.CreateAsync(stream);
        using var bitmap = await decoder.GetSoftwareBitmapAsync();
        var result = await _engine.RecognizeAsync(bitmap);
        var text = Normalize(result.Text);
        return _terms.Count(t => text.Contains(t, StringComparison.Ordinal));
    }
}
