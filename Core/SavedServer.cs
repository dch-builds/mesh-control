using System.Text.Json.Serialization;

namespace MeshControl.Core;

/// <summary>
/// Un serveur MeshCentral enregistré dans la liste des serveurs, avec tout ce
/// qui ne vaut que pour lui : compte, secrets, favoris, dossiers.
///
/// Les réglages gardent à plat les valeurs du serveur ACTIF (Host, Username,
/// favoris…) : c'est ce que lit toute l'application. La fiche du serveur actif
/// en est la copie, mise à jour à chaque enregistrement (voir
/// <see cref="ServerCatalog.SyncActive"/>) ; changer de serveur échange les
/// deux (<see cref="ServerCatalog.SwitchTo"/>). Ce choix laisse intact le code
/// qui lit les réglages, et un fichier écrit par cette version reste lisible
/// par une version antérieure, qui ne voit que le serveur actif.
/// </summary>
public sealed class SavedServer
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Nom choisi par l'utilisateur ; vide : on affiche l'adresse.</summary>
    public string DisplayName { get; set; } = "";

    /// <summary>Adresse nom[:port], sans schéma.</summary>
    public string Host { get; set; } = "";
    public string Username { get; set; } = "";
    public bool AllowSelfSigned { get; set; }
    public bool RememberCredentials { get; set; } = true;

    // MARK: - Affichage propre au serveur

    public string? SelectedFolder { get; set; }
    public List<string> FavoriteNodeIds { get; set; } = new();
    public List<string> RecentNodeIds { get; set; } = new();
    public List<string> CollapsedGroups { get; set; } = new();
    public List<string> PinnedFolders { get; set; } = new();
    public List<string> HiddenFolders { get; set; } = new();
    public List<SavedTunnel> SavedTunnels { get; set; } = new();

    // MARK: - Secrets (version Windows)
    //
    // Chiffrés DPAPI comme dans AppSettings, dont ils sont la copie. La version
    // macOS les laisse vides : ses secrets vont au Trousseau, sous une clé qui
    // contient déjà le serveur et le compte.

    public string? ProtectedPassword { get; set; }
    public string? ProtectedTwoFactorCookie { get; set; }
    public DateTime? TwoFactorCookieExpiry { get; set; }
    public string? ProtectedLoginTokenUser { get; set; }
    public string? ProtectedLoginTokenPass { get; set; }

    /// <summary>Nom du jeton de connexion de ce poste sur ce serveur (les deux versions).</summary>
    public string? LoginTokenName { get; set; }

    /// <summary>Nom affiché : le nom choisi, ou l'adresse à défaut.</summary>
    [JsonIgnore]
    public string Label => string.IsNullOrWhiteSpace(DisplayName) ? Host : DisplayName.Trim();
}

/// <summary>
/// Ce que les réglages de chaque interface exposent à <see cref="ServerCatalog"/> :
/// la liste, le serveur actif, et la copie entre leurs champs à plat et une fiche.
/// </summary>
public interface IServerCatalogSettings
{
    List<SavedServer> Servers { get; }
    Guid? ActiveServerId { get; set; }

    /// <summary>Adresse du serveur actif, telle que lue par l'application.</summary>
    string Host { get; }

    /// <summary>Recopie l'état du serveur actif dans la fiche donnée.</summary>
    void CaptureServer(SavedServer target);

    /// <summary>Fait de la fiche donnée l'état du serveur actif.</summary>
    void LoadServer(SavedServer source);
}

/// <summary>
/// Liste des serveurs enregistrés : migration depuis l'ancien serveur unique,
/// ajout, bascule, retrait. Écrit une fois pour les deux interfaces.
/// </summary>
public static class ServerCatalog
{
    /// <summary>
    /// Met la liste en cohérence avec le serveur actif. Au premier lancement de
    /// cette version, le serveur unique des versions précédentes devient la
    /// première fiche : l'utilisateur ne perd ni son compte ni ses favoris.
    /// </summary>
    public static void Migrate(IServerCatalogSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.Host))
        {
            settings.ActiveServerId = null;
            return;
        }

        if (settings.ActiveServerId is { } id && Find(settings, id) is not null) return;

        // Fiche perdue (fichier retouché à la main) : on la retrouve par
        // l'adresse avant d'en créer une nouvelle.
        var server = FindByHost(settings, settings.Host);
        if (server is null)
        {
            server = new SavedServer();
            settings.CaptureServer(server);
            settings.Servers.Add(server);
            Log.Info($"Serveur enregistré dans la liste : {server.Host}", "Réglages");
        }
        settings.ActiveServerId = server.Id;
    }

    /// <summary>Fiche du serveur actif, ou null avant tout choix de serveur.</summary>
    public static SavedServer? Active(IServerCatalogSettings settings)
        => settings.ActiveServerId is { } id ? Find(settings, id) : null;

    /// <summary>
    /// Recopie l'état courant dans la fiche du serveur actif. Appelé avant
    /// chaque enregistrement : la fiche n'est jamais en retard sur le disque.
    /// </summary>
    public static void SyncActive(IServerCatalogSettings settings)
    {
        Migrate(settings);
        if (Active(settings) is { } active) settings.CaptureServer(active);
    }

    public static SavedServer? Find(IServerCatalogSettings settings, Guid id)
        => settings.Servers.FirstOrDefault(s => s.Id == id);

    public static SavedServer? FindByHost(IServerCatalogSettings settings, string host)
    {
        var key = CanonicalHost(host);
        return settings.Servers.FirstOrDefault(s =>
            string.Equals(CanonicalHost(s.Host), key, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Serveurs dans l'ordre d'affichage : par nom.</summary>
    public static List<SavedServer> Ordered(IServerCatalogSettings settings)
        => settings.Servers
            .OrderBy(s => s.Label, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    /// <summary>
    /// Adresse sous sa forme canonique, nom[:port] : le schéma et la barre
    /// finale qu'on colle souvent depuis le navigateur n'y ont pas leur place,
    /// et deux écritures d'un même serveur ne doivent pas faire deux fiches.
    /// </summary>
    public static string CanonicalHost(string host)
        => new ServerProfile { Host = host }.BaseUri?.Authority ?? host.Trim();

    /// <summary>
    /// Enregistre un serveur, ou renvoie sa fiche s'il l'est déjà. Ne change
    /// pas de serveur actif : c'est le rôle de <see cref="SwitchTo"/>.
    /// </summary>
    public static SavedServer Add(IServerCatalogSettings settings, string host, bool allowSelfSigned)
    {
        if (FindByHost(settings, host) is { } existing)
        {
            existing.AllowSelfSigned = allowSelfSigned;
            return existing;
        }

        var server = new SavedServer
        {
            Host = CanonicalHost(host),
            AllowSelfSigned = allowSelfSigned,
        };
        settings.Servers.Add(server);
        Log.Info($"Serveur ajouté : {server.Host}", "Réglages");
        return server;
    }

    /// <summary>
    /// Fait d'un serveur enregistré le serveur actif : l'état du serveur quitté
    /// est d'abord rangé dans sa fiche, puis celui du serveur choisi est chargé.
    /// </summary>
    public static SavedServer? SwitchTo(IServerCatalogSettings settings, Guid id)
    {
        var target = Find(settings, id);
        if (target is null) return null;

        SyncActive(settings);
        settings.LoadServer(target);
        settings.ActiveServerId = target.Id;
        Log.Info($"Serveur actif : {target.Host}", "Réglages");
        return target;
    }

    /// <summary>
    /// Retire un serveur de la liste. Si c'était le serveur actif, le premier
    /// des serveurs restants le remplace ; sans serveur restant, l'état courant
    /// est vidé et l'application revient au choix du serveur.
    /// </summary>
    /// <returns>Le serveur actif après le retrait, ou null.</returns>
    public static SavedServer? Remove(IServerCatalogSettings settings, Guid id)
    {
        var server = Find(settings, id);
        if (server is null) return Active(settings);

        bool wasActive = settings.ActiveServerId == id;
        settings.Servers.Remove(server);
        Log.Info($"Serveur retiré : {server.Host}", "Réglages");
        if (!wasActive) return Active(settings);

        var next = Ordered(settings).FirstOrDefault();
        settings.LoadServer(next ?? new SavedServer());
        settings.ActiveServerId = next?.Id;
        return next;
    }
}
