using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MeshControl.Core;

/// <summary>Nouveautés d'une version publiée, dans la langue de l'interface.</summary>
public sealed record ReleaseNote(Version Version, IReadOnlyList<NoteBlock> Blocks, string PageUrl);

public enum NoteBlockKind { Heading, Bullet, Paragraph }

/// <summary>Un bloc des notes : titre, puce (avec son niveau d'imbrication) ou paragraphe.</summary>
public sealed record NoteBlock(NoteBlockKind Kind, int Level, IReadOnlyList<NoteSpan> Spans);

/// <summary>Un morceau de texte : gras, code, ou lien vers <see cref="Link"/>.</summary>
public sealed record NoteSpan(string Text, bool Bold = false, bool Code = false, string? Link = null);

/// <summary>
/// Notes de version, lues sur les releases GitHub du dépôt de distribution.
///
/// Velopack n'en transporte aucune : le paquet est construit avant que les
/// notes soient écrites, sur la page de la release, au moment de la publier.
/// Cette page porte une section « # Français » et une section « # English » ;
/// on ne garde que celle de la langue de l'interface, et seulement le
/// sous-ensemble du Markdown qui y sert (titres, puces, gras, code, liens).
/// </summary>
public static class ReleaseNotes
{
    private const string Repository = "dch-builds/mesh-control-releases";

    /// <summary>Au-delà, on renvoie à GitHub plutôt que d'empiler les versions.</summary>
    private const int MaxVersions = 5;

    /// <summary>Page d'une release, à ouvrir dans le navigateur.</summary>
    public static string PageUrl(string version) => $"https://github.com/{Repository}/releases/tag/{version}";

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        // L'API GitHub refuse les requêtes sans User-Agent. Nom générique :
        // rien qui désigne l'utilisateur ou son serveur.
        client.DefaultRequestHeaders.UserAgent.ParseAdd("MeshControl-Updater");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    /// <summary>
    /// Nouveautés des versions publiées après <paramref name="current"/>,
    /// jusqu'à <paramref name="target"/> comprise, de la plus récente à la plus
    /// ancienne. Liste vide si GitHub ne répond pas : l'appelant propose alors
    /// le lien vers la page.
    /// </summary>
    public static async Task<IReadOnlyList<ReleaseNote>> FetchAsync(Version current, Version target,
                                                                    CancellationToken ct = default)
    {
        try
        {
            var json = await Http.GetStringAsync($"https://api.github.com/repos/{Repository}/releases?per_page=30", ct)
                                 .ConfigureAwait(false);
            using var doc = JsonDocument.Parse(json);

            var notes = new List<ReleaseNote>();
            foreach (var release in doc.RootElement.EnumerateArray())
            {
                if (release.TryGetProperty("draft", out var draft) && draft.GetBoolean()) continue;
                if (release.TryGetProperty("prerelease", out var pre) && pre.GetBoolean()) continue;
                var tag = release.GetProperty("tag_name").GetString();
                if (!Version.TryParse(tag, out var version)) continue;
                if (version <= current || version > target) continue;

                var body = release.TryGetProperty("body", out var b) ? b.GetString() ?? "" : "";
                var blocks = Parse(LanguageSection(body, UiLanguage.Current));
                if (blocks.Count > 0) notes.Add(new ReleaseNote(version, blocks, PageUrl(tag!)));
            }
            return notes.OrderByDescending(n => n.Version).Take(MaxVersions).ToList();
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            Log.Warning($"Notes de version indisponibles : {ex.Message}", "Mise à jour");
            return [];
        }
    }

    /// <summary>
    /// Section de la langue demandée (« # Français » ou « # English »),
    /// arrêtée au premier trait « --- » : il sépare les langues, puis le pied
    /// de page. Le texte entier si la release n'a pas de sections.
    /// </summary>
    public static string LanguageSection(string body, string language)
    {
        var lines = body.Replace("\r\n", "\n").Split('\n');
        var wanted = language == UiLanguage.French ? "# Fran\u00e7ais" : "# English";   // titres de section des notes, pas un texte affiché

        var start = Array.FindIndex(lines, l => l.Trim().Equals(wanted, StringComparison.OrdinalIgnoreCase));
        // Sections présentes, mais pas celle-ci : rien à montrer dans cette langue.
        if (start < 0 && lines.Any(l => l.StartsWith("# ", StringComparison.Ordinal))) return "";

        var section = new StringBuilder();
        for (var i = start + 1; i < lines.Length; i++)
        {
            var trimmed = lines[i].Trim();
            if (trimmed == "---" || (i > start + 1 && trimmed.StartsWith("# ", StringComparison.Ordinal))) break;
            section.Append(lines[i]).Append('\n');
        }
        return section.ToString();
    }

    // MARK: - Markdown

    /// <summary>
    /// Découpe le Markdown des notes en blocs. Une ligne en retrait qui n'est
    /// pas une puce prolonge le bloc précédent, comme dans le texte d'origine
    /// coupé à 80 colonnes.
    /// </summary>
    public static IReadOnlyList<NoteBlock> Parse(string markdown)
    {
        var blocks = new List<(NoteBlockKind Kind, int Level, StringBuilder Text)>();
        var open = false;

        foreach (var raw in markdown.Replace("\r\n", "\n").Split('\n'))
        {
            var line = raw.TrimEnd();
            if (line.Trim().Length == 0) { open = false; continue; }

            var indent = line.Length - line.TrimStart().Length;
            var text = line.Trim();

            if (text.StartsWith('#'))
            {
                var level = text.TakeWhile(c => c == '#').Count();
                blocks.Add((NoteBlockKind.Heading, level, new StringBuilder(text[level..].Trim())));
                open = false;
            }
            else if (text.StartsWith("- ", StringComparison.Ordinal) || text.StartsWith("* ", StringComparison.Ordinal))
            {
                blocks.Add((NoteBlockKind.Bullet, indent / 2, new StringBuilder(text[2..].Trim())));
                open = true;
            }
            else if (open && blocks.Count > 0)
            {
                blocks[^1].Text.Append(' ').Append(text);
            }
            else
            {
                blocks.Add((NoteBlockKind.Paragraph, 0, new StringBuilder(text)));
                open = true;
            }
        }

        return blocks.Select(b => new NoteBlock(b.Kind, b.Level, ParseInline(b.Text.ToString()))).ToList();
    }

    private static readonly Regex Inline = new(
        @"!\[[^\]]*\]\((?<image>https?://[^)\s]+)\)|\*\*(?<bold>.+?)\*\*|`(?<code>[^`]+)`|\[(?<text>[^\]]+)\]\((?<url>https?://[^)\s]+)\)",
        RegexOptions.Compiled);

    /// <summary>Gras, code, liens et images ; le reste reste du texte brut.</summary>
    public static IReadOnlyList<NoteSpan> ParseInline(string text)
    {
        var spans = new List<NoteSpan>();
        var position = 0;
        foreach (Match match in Inline.Matches(text))
        {
            if (match.Index > position) spans.Add(new NoteSpan(text[position..match.Index]));

            // Image (une animation, le plus souvent) : la fenêtre ne l'affiche
            // pas, un lien l'ouvre dans le navigateur.
            if (match.Groups["image"].Success)
                spans.Add(new NoteSpan(Strings.Update_ViewAnimation, Link: match.Groups["image"].Value));
            else if (match.Groups["bold"].Success) spans.Add(new NoteSpan(match.Groups["bold"].Value, Bold: true));
            else if (match.Groups["code"].Success) spans.Add(new NoteSpan(match.Groups["code"].Value, Code: true));
            else spans.Add(new NoteSpan(match.Groups["text"].Value, Link: match.Groups["url"].Value));

            position = match.Index + match.Length;
        }
        if (position < text.Length) spans.Add(new NoteSpan(text[position..]));
        return spans;
    }
}
