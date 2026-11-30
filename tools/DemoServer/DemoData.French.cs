using System.Globalization;

namespace MeshControl.DemoServer;

/// <summary>
/// Jeu de données français (option --lang fr, par défaut). Même entreprise,
/// mêmes machines et mêmes états que le jeu anglais (DemoData.English.cs) :
/// toute machine ajoutée ou modifiée ici l'est aussi là-bas.
/// </summary>
internal sealed class FrenchDemoData : DemoData
{
    public override DemoLanguage Language => DemoLanguage.French;
    public override CultureInfo Culture { get; } = new("fr-FR");
    public override string ImageSuffix => "";

    // MARK: - Comptes, groupes et machines

    public override DemoUser Me { get; } = new("camille.martin", "Camille Martin", "camille.martin@example.com");

    private static readonly DemoUser Julien = new("julien.bernard", "Julien Bernard", "julien.bernard@example.com");
    private static readonly DemoUser Sophie = new("sophie.laurent", "Sophie Laurent", "sophie.laurent@example.com");

    public override IReadOnlyList<DemoUser> Colleagues { get; } = [Julien, Sophie];

    public override List<DemoMesh> BuildMeshes() =>
    [
        new("accueil", "Accueil", "Postes de l'accueil et de la salle de réunion"),
        new("compta", "Comptabilité", "Service comptable — 2e étage"),
        new("direction", "Direction", "Postes de la direction"),
        new("atelier", "Atelier", "Postes de production et poste de numérisation"),
        new("serveurs", "Serveurs", "Salle serveurs et machines virtuelles"),
        new("teletravail", "Télétravail", "Portables des collaborateurs nomades"),
    ];

    public override List<DemoNode> BuildNodes() =>
    [
        // Accueil
        Win11("accueil", "ACCUEIL-01", SiegeIp, online: true, desc: "Poste d'accueil"),
        Win11("accueil", "SALLE-REUNION", SiegeIp, online: false, seenMinutesAgo: 130, desc: "PC de la salle de réunion"),

        // Comptabilité
        Win11("compta", "COMPTA-01", SiegeIp, online: true, displays: 2)
            .WithSession("kvm", Julien),
        Win11("compta", "COMPTA-02", SiegeIp, online: true),
        Win11("compta", "COMPTA-03", SiegeIp, online: true),
        Win11("compta", "COMPTA-04", SiegeIp, online: false, seenMinutesAgo: 3 * 24 * 60 + 40),
        Win11("compta", "COMPTA-05", SiegeIp, online: true),

        // Direction
        Win11("direction", "DIR-PORTABLE", SiegeIp, online: true, laptop: true),
        Mac("direction", "DIR-MACBOOK", SiegeIp, online: true),
        Win11("direction", "DIR-ASSISTANTE", SiegeIp, online: false, seenMinutesAgo: 14 * 60),

        // Atelier
        Win10("atelier", "ATELIER-PC01", AtelierIp, online: true),
        Win10("atelier", "ATELIER-PC02", AtelierIp, online: true),
        Win10("atelier", "ATELIER-PC03", AtelierIp, online: false, seenMinutesAgo: 45 * 24 * 60,
              desc: "Remplacé, à retirer du parc"),
        Win10("atelier", "ATELIER-SCAN", AtelierIp, online: true, desc: "Poste de numérisation"),

        // Serveurs
        WinServer("serveurs", "SRV-AD01", "192.0.2.10", online: true, desc: "Contrôleur de domaine"),
        WinServer("serveurs", "SRV-FICHIERS", "192.0.2.11", online: true, desc: "Partages de fichiers")
            .WithSession("terminal", Sophie),
        Linux("serveurs", "SRV-WEB01", "192.0.2.20", "Ubuntu 24.04.1 LTS", online: true, desc: "Intranet"),
        Linux("serveurs", "SRV-BACKUP", "192.0.2.21", "Debian GNU/Linux 12 (bookworm)", online: true,
              desc: "Sauvegardes nocturnes"),
        Linux("serveurs", "SRV-SUPERVISION", "192.0.2.22", "Ubuntu 22.04.5 LTS", online: false,
              seenMinutesAgo: 22, desc: "Supervision du réseau"),

        // Télétravail
        Win11("teletravail", "PORTABLE-01", "203.0.113.54", online: true, laptop: true),
        Win11("teletravail", "PORTABLE-02", "203.0.113.87", online: false, laptop: true, seenMinutesAgo: 26 * 60),
        Win11("teletravail", "PORTABLE-03", "203.0.113.120", online: false, laptop: true, seenMinutesAgo: 5 * 24 * 60),
        Win11("teletravail", "PORTABLE-04", "203.0.113.203", online: false, laptop: true,
              seenMinutesAgo: 62 * 24 * 60),
        Mac("teletravail", "MACBOOK-COMMERCIAL", "203.0.113.31", online: true),
    ];

    public override string LocalUser(DemoNode node) => node.MeshKey switch
    {
        "accueil" => "accueil",
        "compta" => "compta",
        "direction" => "direction",
        "atelier" => "atelier",
        "teletravail" => "nomade",
        _ when node.Os is OsKind.Linux => "admin",
        _ => Administrator,
    };

    protected override string Windows11Desc => "Microsoft Windows 11 Professionnel - 24H2/26100";
    protected override string Windows10Desc => "Microsoft Windows 10 Professionnel - 22H2/19045";

    // MARK: - Domaine et comptes Windows

    public override string Domain => "EXEMPLE";
    public override string DnsDomain => "exemple.local";
    public override string DomainController => "srv-ad01";
    public override string Administrator => "Administrateur";
    public override string SystemAccount => "AUTORITE NT\\Système";
    public override string LocalServiceAccount => "AUTORITE NT\\SERVICE LOCAL";
    public override string NetworkServiceAccount => "AUTORITE NT\\SERVICE RÉSEAU";

    // MARK: - Fichiers

    public override DemoFileNames Files { get; } = new()
    {
        InvoiceApp = "Factures Pro",
        InvoiceExe = "FacturesPro.exe",
        License = "licence.txt",

        BackupProcedure = "Procédure de sauvegarde.pdf",
        SupplierList = "Liste des fournisseurs.xlsx",
        InvoicesFolder = "Factures 2026",
        InvoicePrefix = "F-2026-",
        Templates = "Modèles",
        LetterTemplate = "Courrier type.docx",
        QuoteTemplate = "Devis type.xlsx",
        Budget = "Budget 2027 — prévisionnel.xlsx",
        MeetingMinutes = "Compte rendu réunion 14-11.docx",
        PrinterDriver = "pilote-imprimante-v5.2.zip",
        BankStatement = "releve-bancaire-octobre.pdf",

        WorkstationInventory = "inventaire-postes.csv",
        NightlyBackupScript = "sauvegarde-nocturne.ps1",
        ProfileCleanupScript = "nettoyage-profils.ps1",
        Shares = "Partages",
        CommonShare = "Commun",
        LeaveSchedule = "Planning des congés 2027.xlsx",
        StaffDirectory = "Annuaire interne.pdf",
        AccountingShare = "Comptabilité",
        YearEndClose = "Clôture 2026",
        ManagementShare = "Direction",
        WorkshopShare = "Atelier",
        Drawings = "Plans",

        BackupScript = "sauvegarde.sh",
        LogRotationScript = "rotation-logs.sh",
        DiskCheckScript = "verif-disques.sh",
        BackupArchivePrefix = "sauvegarde-",

        CustomerPresentation = "Présentation clients.key",
        ContractTemplate = "Contrat type.pages",
        PriceList = "Tarifs 2027.numbers",
        Catalog = "catalogue-2027.pdf",
    };

    // MARK: - Informations système

    public override string OsArchitecture64 => "64 bits";
    protected override string GigabyteUnit => "Go";
    public override string ServerManufacturer => "Exemple Systèmes";
    public override string ServerModel => "Serveur rack XR-200 (machine virtuelle)";
    public override string PcManufacturer => "Exemple Informatique";
    public override string LaptopModel => "Portable Pro 14 G5";
    public override string DesktopModel => "Poste bureautique M70";
    public override string FirmwareVendor => "Exemple Firmware";
    public override string MacFirmwareDate => "15/10/2024";

    // MARK: - Divers

    public override string Clipboard => "Facture F-2026-0412 — 1 240,00 €";
    public override string NotesMachine => "ACCUEIL-01";
    public override string NotesPaste => @"\\SRV-FICHIERS\Commun\pilote-imprimante-v5.2.zip";
    public override string NotesCopy => "COMPTA-03";
    public override string DefaultGuestName => "Invité";
    public override string DownloadedFileLine => "Fichier de démonstration Mesh Control — contenu fictif.\n";

    public override string LinuxNotes =>
        "- Vérifier la rotation des journaux nginx\r\n- Renouveler le certificat de l'intranet en janvier\r\n"
        + "- Prévoir la mise à jour vers la version suivante\r\n";

    // MARK: - Terminal Windows

    public override string CmdBanner =>
        "Microsoft Windows [version 10.0.26100.2314]\r\n(c) Microsoft Corporation. Tous droits réservés.\r\n\r\n";

    public override string PowerShellBanner =>
        "Windows PowerShell\r\nCopyright (C) Microsoft Corporation. Tous droits réservés.\r\n\r\n";

    public override string VerOutput => "\r\nMicrosoft Windows [version 10.0.26100.2314]\r\n\r\n";

    public override string WhoAmISystem => "autorite nt\\système";

    public override string IpConfig(string ip) =>
        "\r\nConfiguration IP de Windows\r\n\r\n\r\nCarte Ethernet Ethernet :\r\n\r\n"
        + $"   Suffixe DNS propre à la connexion. . . : {DnsDomain}\r\n"
        + $"   Adresse IPv4. . . . . . . . . . . . . .: {ip}\r\n"
        + "   Masque de sous-réseau. . . . . . . . . : 255.255.255.0\r\n"
        + "   Passerelle par défaut. . . . . . . . . : 192.168.10.1\r\n\r\n";

    public override string Ping(string target) =>
        $"\r\nEnvoi d’une requête 'ping' sur {target} [192.168.10.10] avec 32 octets de données :\r\n"
        + string.Concat(Enumerable.Repeat("Réponse de 192.168.10.10 : octets=32 temps<1ms TTL=128\r\n", 4))
        + "\r\nStatistiques Ping pour 192.168.10.10:\r\n"
        + "    Paquets : envoyés = 4, reçus = 4, perdus = 0 (perte 0%),\r\n\r\n";

    public override string GpUpdate =>
        "Mise à jour de la stratégie...\r\n\r\n"
        + "La mise à jour de la stratégie d’ordinateur s’est terminée sans erreur.\r\n"
        + "La mise à jour de la stratégie utilisateur s’est terminée sans erreur.\r\n\r\n";

    public override string SystemInfo(string host, string osName, DateTime bootTime) =>
        $"\r\nNom de l’hôte:                              {host}\r\n"
        + $"Nom du système d’exploitation:              {osName}\r\n"
        + "Fabricant du système d’exploitation:        Microsoft Corporation\r\n"
        + "Configuration du système d’exploitation:    Station de travail membre\r\n"
        + "Propriétaire enregistré:                    Service informatique\r\n"
        + "Organisation enregistrée:                   Exemple\r\n"
        + $"Heure de démarrage du système:              {bootTime.ToString("dd/MM/yyyy, HH:mm:ss", Culture)}\r\n"
        + $"Domaine:                                    {DnsDomain}\r\n\r\n";

    public override string GetDate(DateTime now) => $"\r\n{now.ToString("dddd d MMMM yyyy HH:mm:ss", Culture)}\r\n\r\n\r\n";

    public override string TaskListHeader =>
        "\r\nNom de l’image                 PID Nom de la sessio Numéro de s Utilisation\r\n"
        + "========================= ======== ================ =========== ============\r\n";

    public override string TaskListMemoryUnit => "Ko";

    public override IReadOnlyDictionary<string, string> ServiceLabels { get; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["BITS"] = "Service de transfert intelligent en arrière-plan",
            ["Dhcp"] = "Client DHCP",
            ["Dnscache"] = "Client DNS",
            ["EventLog"] = "Journal d’événements Windows",
            ["Mesh Agent"] = "Mesh Agent",
            ["Spooler"] = "Spouleur d’impression",
            ["W32Time"] = "Temps Windows",
            ["WinRM"] = "Gestion à distance de Windows",
            ["wuauserv"] = "Windows Update",
        };

    public override string RestartServiceWarning(string label) =>
        $"\x1b[33mAVERTISSEMENT : Attente du démarrage du service « {label} »...\x1b[0m\r\n";

    public override string CmdNotRecognized(string command) =>
        $"'{command}' n’est pas reconnu en tant que commande interne\r\n"
        + "ou externe, un programme exécutable ou un fichier de commandes.\r\n\r\n";

    public override string PsNotRecognized(string command) =>
        $"\x1b[91m{command} : Le terme «{command}» n'est pas reconnu comme nom d'applet de commande, "
        + "fonction, fichier de script ou programme exécutable. Vérifiez l'orthographe du nom, ou si un chemin "
        + "d'accès existe, vérifiez que le chemin d'accès est correct et réessayez.\x1b[0m\r\n";

    public override string CmdPathNotFound => "Le chemin d’accès spécifié est introuvable.\r\n\r\n";

    public override string PsPathNotFound(string path) =>
        $"\x1b[91mSet-Location : Impossible de trouver le chemin d'accès « {path} », car il n'existe pas.\x1b[0m\r\n";

    public override string CmdDirHeader(char drive, string directory) =>
        $" Le volume dans le lecteur {drive} s’appelle Système\r\n Le numéro de série du volume est 4E2A-91C7\r\n\r\n"
        + $" Répertoire de {directory}\r\n\r\n";

    public override string CmdFileNotFound => "Fichier introuvable\r\n\r\n";

    public override string CmdDirDate(DateTimeOffset date) => date.ToString("dd/MM/yyyy  HH:mm", Culture);

    public override string CmdDirFooter(int files, long bytes, int directories) =>
        string.Create(Culture, $"{files,16} fichier(s)    {bytes,14:N0} octets\r\n")
        + $"{directories,16} Rép(s)  287 034 912 768 octets libres\r\n\r\n";

    public override string PsDirHeader(string directory) =>
        $"\r\n\r\n    Répertoire : {directory}\r\n\r\n\r\n"
        + "Mode                 LastWriteTime         Length Name\r\n"
        + "----                 -------------         ------ ----\r\n";

    public override string PsDirDate(DateTimeOffset date) => date.ToString("dd/MM/yyyy     HH:mm", Culture);
}
