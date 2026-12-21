using MeshControl.Core;

namespace MeshControl.Files;

/// <summary>
/// Éléments coupés ou copiés dans la liste distante, en attente d'être collés
/// dans un autre dossier de la même machine.
/// </summary>
public sealed record RemoteClipboard(string SourceDirectory, IReadOnlyList<FileEntry> Items, bool Cut);

/// <summary>Ce qui a été collé, et ce qui n'a pas pu l'être.</summary>
public sealed record PasteResult(IReadOnlyList<string> Pasted, IReadOnlyList<string> Failed);

/// <summary>
/// Copier, couper et coller sur la machine distante, pour les deux interfaces.
///
/// L'agent MeshCentral ne sait copier ou déplacer que des fichiers, sans
/// jamais répondre : un dossier est donc recréé ici, niveau par niveau, et
/// chaque collage se termine par une relecture qui dit ce qui est vraiment
/// arrivé. Un déplacement passe d'abord par un renommage relatif
/// (« ../autre/nom »), instantané sur un même disque, dossiers compris.
/// </summary>
public static class RemotePaste
{
    /// <summary>
    /// Attente d'une relecture qui suit une copie : l'agent ne répond qu'une
    /// fois les fichiers copiés, ce qui peut être long pour de gros fichiers.
    /// </summary>
    private static readonly TimeSpan WorkTimeout = TimeSpan.FromMinutes(30);

    /// <summary>Au-delà, un dossier est sans doute choisi par erreur.</summary>
    private const int MaxFiles = 10_000;
    private const int MaxDepth = 64;

    /// <summary>
    /// Raison de refuser ce collage, à montrer telle quelle ; null s'il est possible.
    /// </summary>
    public static string? Refusal(FilesSession session, RemoteClipboard clip, string destination)
    {
        var source = Components(clip.SourceDirectory);
        var target = Components(destination);
        var comparison = NameComparison(session);

        if (clip.Cut && SameComponents(source, target, comparison)) return Strings.Files_PasteAlreadyHere;

        // Coller un dossier dans lui-même, ou dans l'un de ses sous-dossiers,
        // recopierait sa propre copie sans fin.
        foreach (var item in clip.Items.Where(i => i.Kind == FileKind.Directory))
        {
            var folder = source.Append(item.Name).ToList();
            if (target.Count >= folder.Count
                && SameComponents(folder, target.Take(folder.Count).ToList(), comparison))
                return Strings.Files_PasteIntoItself;
        }
        return null;
    }

    /// <summary>
    /// Éléments du presse-papiers qui portent déjà un nom du dossier de
    /// destination. Aucun quand on colle dans le dossier d'origine : la copie
    /// y prend alors un nouveau nom, comme dans l'Explorateur.
    /// </summary>
    public static IReadOnlyList<FileEntry> Conflicts(FilesSession session, RemoteClipboard clip,
                                                     string destination, IEnumerable<FileEntry> destinationEntries)
    {
        var comparison = NameComparison(session);
        if (SameComponents(Components(clip.SourceDirectory), Components(destination), comparison)) return [];

        var names = new HashSet<string>(destinationEntries.Select(e => e.Name), Comparer(session));
        return clip.Items.Where(i => names.Contains(i.Name)).ToList();
    }

    /// <summary>
    /// Colle les éléments dans <paramref name="destination"/>. Les éléments
    /// du même nom y sont remplacés (fichiers) ou complétés (dossiers) :
    /// l'appelant a demandé confirmation avant.
    /// </summary>
    public static Task<PasteResult> PasteAsync(FilesSession session, RemoteClipboard clip, string destination,
                                               CancellationToken ct = default)
    {
        if (Refusal(session, clip, destination) is { } refusal) throw new MeshException(refusal);

        var sameFolder = SameComponents(Components(clip.SourceDirectory), Components(destination),
                                        NameComparison(session));
        if (clip.Cut) return MoveAsync(session, clip, destination, ct);
        return sameFolder ? DuplicateAsync(session, clip, destination, ct)
                          : CopyAsync(session, clip.SourceDirectory, clip.Items, destination, ct);
    }

    // MARK: - Copie

    private static async Task<PasteResult> CopyAsync(FilesSession session, string source,
                                                     IReadOnlyList<FileEntry> items, string destination,
                                                     CancellationToken ct)
    {
        var budget = new Budget();
        var failed = new List<string>();

        var files = items.Where(i => i.Kind == FileKind.File).Select(i => i.Name).ToList();
        if (files.Count > 0) await session.CopyFilesAsync(source, files, destination).ConfigureAwait(false);
        budget.Add(files.Count);

        foreach (var folder in items.Where(i => i.Kind == FileKind.Directory))
        {
            var complete = await CopyTreeAsync(session, session.CombinePath(source, folder.Name),
                                               session.CombinePath(destination, folder.Name), 0, budget, ct)
                                .ConfigureAwait(false);
            if (!complete) failed.Add(folder.Name);
        }

        // Relue après les copies (l'agent les traite dans l'ordre) : dit
        // lesquelles ont abouti.
        var after = await ListOrThrowAsync(session, destination, ct).ConfigureAwait(false);
        var pasted = new List<string>();
        foreach (var item in items)
        {
            if (failed.Contains(item.Name)) continue;
            var copy = after.FirstOrDefault(e => string.Equals(e.Name, item.Name, NameComparison(session)));
            // Un fichier du même nom qui n'a pas été remplacé garde sa taille :
            // seule une taille identique compte pour une copie réussie.
            if (copy is not null && (item.Kind != FileKind.File || copy.Size == item.Size)) pasted.Add(item.Name);
            else failed.Add(item.Name);
        }
        return new PasteResult(pasted, failed);
    }

    /// <summary>
    /// Recrée un dossier et son contenu. Faux si un fichier au moins manque à
    /// l'arrivée ; la copie continue alors pour le reste.
    /// </summary>
    private static async Task<bool> CopyTreeAsync(FilesSession session, string source, string destination,
                                                  int depth, Budget budget, CancellationToken ct)
    {
        if (depth > MaxDepth) throw new MeshException(string.Format(Strings.Transfer_TooDeep, MaxDepth));

        await session.EnsureDirectoryAsync(destination, ct, WorkTimeout).ConfigureAwait(false);
        var entries = await session.ListDirectoryAsync(source, ct, WorkTimeout).ConfigureAwait(false);
        if (entries is null) return false;

        var files = entries.Where(e => e.Kind == FileKind.File).ToList();
        budget.Add(files.Count);
        if (files.Count > 0)
            await session.CopyFilesAsync(source, files.Select(f => f.Name), destination).ConfigureAwait(false);

        var complete = true;
        foreach (var folder in entries.Where(e => e.Kind == FileKind.Directory && e.Name is not ("." or "..")))
            complete &= await CopyTreeAsync(session, session.CombinePath(source, folder.Name),
                                            session.CombinePath(destination, folder.Name), depth + 1, budget, ct)
                             .ConfigureAwait(false);

        if (files.Count > 0)
        {
            var copied = await session.ListDirectoryAsync(destination, ct, WorkTimeout).ConfigureAwait(false);
            var present = new HashSet<string>(copied?.Where(e => e.Kind == FileKind.File).Select(e => e.Name) ?? [],
                                              Comparer(session));
            complete &= files.All(f => present.Contains(f.Name));
        }
        return complete;
    }

    /// <summary>
    /// Copie dans le dossier d'origine : chaque élément est copié dans un
    /// dossier de passage, puis remonté sous un nouveau nom (« nom - Copie »).
    /// L'agent ne sait copier que sous le même nom, d'où ce détour.
    /// </summary>
    private static async Task<PasteResult> DuplicateAsync(FilesSession session, RemoteClipboard clip,
                                                          string destination, CancellationToken ct)
    {
        var staging = ".meshcontrol-" + Guid.NewGuid().ToString("N")[..8];
        var stagingPath = session.CombinePath(destination, staging);
        await session.EnsureDirectoryAsync(stagingPath, ct, WorkTimeout).ConfigureAwait(false);

        PasteResult copied;
        var renamed = new Dictionary<string, string>();
        try
        {
            copied = await CopyAsync(session, clip.SourceDirectory, clip.Items, stagingPath, ct).ConfigureAwait(false);

            var existing = await ListOrThrowAsync(session, destination, ct).ConfigureAwait(false);
            var taken = new HashSet<string>(existing.Select(e => e.Name), Comparer(session));
            foreach (var name in copied.Pasted)
            {
                var item = clip.Items.First(i => i.Name == name);
                var newName = CopyName(item, taken);
                taken.Add(newName);
                renamed[name] = newName;
                await session.RenameAsync(stagingPath, name, "../" + newName).ConfigureAwait(false);
            }
        }
        finally
        {
            // Le dossier de passage ne doit pas rester : vide si tout est
            // remonté, il ne contient sinon que des copies.
            await session.DeleteAsync(destination, [staging], recursive: true).ConfigureAwait(false);
        }

        var after = await ListOrThrowAsync(session, destination, ct).ConfigureAwait(false);
        var present = new HashSet<string>(after.Select(e => e.Name), Comparer(session));
        var pasted = renamed.Where(p => present.Contains(p.Value)).Select(p => p.Value).ToList();
        var failed = clip.Items.Select(i => i.Name)
                         .Where(n => !renamed.TryGetValue(n, out var newName) || !present.Contains(newName))
                         .ToList();
        return new PasteResult(pasted, failed);
    }

    /// <summary>« Rapport.docx » devient « Rapport - Copie.docx », puis « Rapport - Copie (2).docx »…</summary>
    private static string CopyName(FileEntry item, HashSet<string> taken)
    {
        var isFile = item.Kind == FileKind.File;
        var dot = isFile ? item.Name.LastIndexOf('.') : -1;
        var (stem, extension) = dot > 0 ? (item.Name[..dot], item.Name[dot..]) : (item.Name, "");

        var candidate = string.Format(Strings.Files_CopyName, stem) + extension;
        for (var index = 2; taken.Contains(candidate); index++)
            candidate = string.Format(Strings.Files_CopyNameNumbered, stem, index) + extension;
        return candidate;
    }

    // MARK: - Déplacement

    private static async Task<PasteResult> MoveAsync(FilesSession session, RemoteClipboard clip,
                                                     string destination, CancellationToken ct)
    {
        var source = clip.SourceDirectory;
        var comparer = Comparer(session);

        // 1. Renommage relatif : instantané sur un même disque, dossiers compris.
        if (RelativePrefix(session, source, destination) is { } prefix)
            foreach (var item in clip.Items)
                await session.RenameAsync(source, item.Name, prefix + item.Name).ConfigureAwait(false);

        // 2. Ce qui est resté à sa place (autre disque, nom déjà pris, agent
        //    qui refuse) : fichiers déplacés par l'agent, dossiers recopiés
        //    puis effacés — seulement si tout est bien arrivé.
        var remaining = await ListOrThrowAsync(session, source, ct).ConfigureAwait(false);
        var left = new HashSet<string>(remaining.Select(e => e.Name), comparer);
        var leftover = clip.Items.Where(i => left.Contains(i.Name)).ToList();

        var files = leftover.Where(i => i.Kind == FileKind.File).Select(i => i.Name).ToList();
        if (files.Count > 0) await session.MoveFilesAsync(source, files, destination).ConfigureAwait(false);

        var budget = new Budget();
        foreach (var folder in leftover.Where(i => i.Kind == FileKind.Directory))
        {
            var complete = await CopyTreeAsync(session, session.CombinePath(source, folder.Name),
                                               session.CombinePath(destination, folder.Name), 0, budget, ct)
                                .ConfigureAwait(false);
            if (complete) await session.DeleteAsync(source, [folder.Name], recursive: true).ConfigureAwait(false);
        }

        // 3. Bilan : un élément est déplacé s'il a quitté son dossier et se
        //    trouve dans la destination.
        var before = await ListOrThrowAsync(session, source, ct).ConfigureAwait(false);
        var after = await ListOrThrowAsync(session, destination, ct).ConfigureAwait(false);
        var stillThere = new HashSet<string>(before.Select(e => e.Name), comparer);
        var arrived = new HashSet<string>(after.Select(e => e.Name), comparer);

        var pasted = clip.Items.Where(i => !stillThere.Contains(i.Name) && arrived.Contains(i.Name))
                         .Select(i => i.Name).ToList();
        var failed = clip.Items.Select(i => i.Name).Except(pasted).ToList();
        return new PasteResult(pasted, failed);
    }

    /// <summary>
    /// Chemin relatif qui mène de <paramref name="from"/> à <paramref name="to"/>,
    /// terminé par un séparateur (« ../../Archives/ ») ; null si les deux
    /// dossiers ne sont pas sur le même lecteur Windows.
    /// </summary>
    public static string? RelativePrefix(FilesSession session, string from, string to)
    {
        var a = Components(from);
        var b = Components(to);
        var comparison = NameComparison(session);

        if (session.IsWindows
            && (a.Count == 0 || b.Count == 0
                || !string.Equals(a[0].TrimEnd(':'), b[0].TrimEnd(':'), StringComparison.OrdinalIgnoreCase)))
            return null;

        var common = 0;
        while (common < a.Count && common < b.Count && string.Equals(a[common], b[common], comparison)) common++;

        // « / » : l'agent assemble les chemins avec ce séparateur, que Windows
        // accepte aussi.
        var parts = Enumerable.Repeat("..", a.Count - common).Concat(b.Skip(common)).ToList();
        return parts.Count == 0 ? "" : string.Join("/", parts) + "/";
    }

    // MARK: - Outils

    private static async Task<IReadOnlyList<FileEntry>> ListOrThrowAsync(FilesSession session, string path,
                                                                         CancellationToken ct)
        => await session.ListDirectoryAsync(path, ct, WorkTimeout).ConfigureAwait(false)
           ?? throw new MeshException(string.Format(Strings.Files_FolderReadFailed, path));

    private static List<string> Components(string path)
        => path.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries).ToList();

    private static bool SameComponents(IReadOnlyList<string> a, IReadOnlyList<string> b, StringComparison comparison)
        => a.Count == b.Count && a.Zip(b).All(p => string.Equals(p.First, p.Second, comparison));

    /// <summary>Windows ne distingue pas les majuscules dans les noms ; Linux et macOS si.</summary>
    private static StringComparison NameComparison(FilesSession session)
        => session.IsWindows ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    private static StringComparer Comparer(FilesSession session)
        => session.IsWindows ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    /// <summary>Nombre de fichiers copiés en un collage, plafonné.</summary>
    private sealed class Budget
    {
        private int _files;

        public void Add(int count)
        {
            _files += count;
            if (_files > MaxFiles) throw new MeshException(string.Format(Strings.Transfer_TooManyFiles, MaxFiles));
        }
    }
}
