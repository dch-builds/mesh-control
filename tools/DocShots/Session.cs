using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Resources;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Windows.Automation;

namespace MeshControl.DocShots;

/// <summary>Le serveur de démonstration, lancé pour une langue.</summary>
internal sealed class DemoServer : IDisposable
{
    private readonly Process _process;
    private static readonly HttpClient Http = new(new HttpClientHandler
    {
        ServerCertificateCustomValidationCallback = (_, _, _, _) => true,
    });

    public int Port { get; }

    private DemoServer(Process process, int port)
    {
        _process = process;
        Port = port;
    }

    public static DemoServer Start(string repoRoot, string lang, int port, bool twoFactor = false)
    {
        foreach (var stale in Process.GetProcessesByName("MeshControl.DemoServer")) stale.Kill();

        var exe = Path.Combine(repoRoot, "tools", "DemoServer", "bin", "Release", "net10.0", "MeshControl.DemoServer.exe");
        Build.EnsureBuilt(exe, Path.Combine(repoRoot, "tools", "DemoServer", "DemoServer.csproj"));

        var args = $"--lang {lang} --port {port}" + (twoFactor ? " --2fa" : "");
        var process = Process.Start(new ProcessStartInfo(exe, args)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        })!;
        // Sortie du serveur gardée dans .scratch/docshots, pour diagnostiquer un scénario.
        var logPath = Path.Combine(repoRoot, ".scratch", "docshots", $"demo-server-{lang}{(twoFactor ? "-2fa" : "")}.log");
        Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
        var log = TextWriter.Synchronized(new StreamWriter(logPath, append: false) { AutoFlush = true });
        process.OutputDataReceived += (_, e) => { if (e.Data is not null) log.WriteLine(e.Data); };
        process.ErrorDataReceived += (_, e) => { if (e.Data is not null) log.WriteLine(e.Data); };
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        var server = new DemoServer(process, port);
        Ui.WaitUntil(() =>
        {
            try { return Http.GetAsync(server.Url("/")).Result.IsSuccessStatusCode; }
            catch { return false; }
        }, "serveur de démonstration", 30000);
        return server;
    }

    public string Url(string path) => $"https://localhost:{Port}{path}";

    public sealed record Node(string Name, string Id, bool Online, string Group);

    public List<Node> Nodes()
        => JsonSerializer.Deserialize<List<Node>>(Http.GetStringAsync(Url("/demo/nodes")).Result,
               new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

    public void Post(string path) => Http.PostAsync(Url(path), null).Wait();
    public void Delete(string path) => Http.DeleteAsync(Url(path)).Wait();

    public void Dispose()
    {
        try { if (!_process.HasExited) _process.Kill(); } catch { }
    }
}

/// <summary>Une instance de Mesh Control, isolée dans son propre dossier de données.</summary>
internal sealed class AppInstance : IDisposable
{
    private readonly Process _process;
    public Ui Ui { get; }

    private AppInstance(Process process)
    {
        _process = process;
        Ui = new Ui(process.Id);
    }

    public static AppInstance Launch(string repoRoot, string dataDir, Dictionary<string, object?> settings)
    {
        var exe = Path.Combine(repoRoot, "bin", "Release", "net10.0-windows", "win-x64", "Mesh Control.exe");
        Build.EnsureBuilt(exe, Path.Combine(repoRoot, "MeshControl.csproj"));

        if (Directory.Exists(dataDir)) Directory.Delete(dataDir, recursive: true);
        Directory.CreateDirectory(dataDir);
        File.WriteAllText(Path.Combine(dataDir, "settings.json"),
                          JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));

        var start = new ProcessStartInfo(exe, "--show") { UseShellExecute = false };
        start.Environment["MESHCONTROL_DATA_DIR"] = dataDir;
        var app = new AppInstance(Process.Start(start)!);
        _ = app.Ui.MainWindow;
        Thread.Sleep(1500);
        return app;
    }

    /// <summary>Mot de passe chiffré comme le fait l'application (DPAPI, même entropie).</summary>
    public static string Protect(string password)
        => Convert.ToBase64String(ProtectedData.Protect(
               Encoding.UTF8.GetBytes(password), Convert.FromHexString("57444D52656D6F74652E7631"),
               DataProtectionScope.CurrentUser));

    public void Dispose()
    {
        try { if (!_process.HasExited) _process.Kill(); } catch { }
    }
}

/// <summary>
/// Dossier local neutre montré par le volet « Ce poste » du double volet des
/// fichiers : hors du profil Windows (son fil d'Ariane affiche le chemin
/// complet), et ne contenant que des fichiers inventés, refaits pour chaque
/// langue. Seuls ces fichiers y sont créés ou retirés.
/// </summary>
internal static class DemoLocalFolder
{
    public const string Root = @"C:\Users\Public\Documents\Mesh Control Demo";

    public sealed record DemoFile(string Name, int Size);

    private static readonly DemoFile[] French =
    [
        new("Bon de commande 2026-118.pdf", 48_312),
        new("Planning interventions.xlsx", 23_904),
        new("pilote-imprimante-v5.2.zip", 1_284_096),
        new("Procédure de sauvegarde.docx", 31_550),
        new("Inventaire des postes.csv", 6_208),
    ];

    private static readonly DemoFile[] English =
    [
        new("Purchase order 2026-118.pdf", 48_312),
        new("Service schedule.xlsx", 23_904),
        new("printer-driver-v5.2.zip", 1_284_096),
        new("Backup procedure.docx", 31_550),
        new("Workstation inventory.csv", 6_208),
    ];

    public static IReadOnlyList<DemoFile> Files(string lang) => lang == "en" ? English : French;

    public static void Prepare(string lang)
    {
        Directory.CreateDirectory(Root);
        foreach (var f in French.Concat(English))
        {
            var path = Path.Combine(Root, f.Name);
            if (File.Exists(path)) File.Delete(path);
        }
        foreach (var f in Files(lang))
        {
            // Contenu de remplissage : ces fichiers ne sont jamais ouverts.
            var filler = Encoding.ASCII.GetBytes("Mesh Control - fichier de demonstration / demo file. ");
            var bytes = new byte[f.Size];
            for (var i = 0; i < bytes.Length; i++) bytes[i] = filler[i % filler.Length];
            File.WriteAllBytes(Path.Combine(Root, f.Name), bytes);
        }
    }
}

internal static class Build
{
    public static void EnsureBuilt(string output, string project)
    {
        if (File.Exists(output)) return;
        Console.WriteLine($"Compilation de {Path.GetFileName(project)}…");
        using var p = Process.Start(new ProcessStartInfo("dotnet", $"build \"{project}\" -c Release -nologo -v q")
        {
            UseShellExecute = false,
        })!;
        p.WaitForExit();
        if (p.ExitCode != 0 || !File.Exists(output)) throw new InvalidOperationException($"Compilation de {project} impossible.");
    }
}

/// <summary>
/// Textes de l'application dans la langue de la capture. Les scénarios citent
/// le texte français ; on retrouve sa clé dans la table, puis sa traduction.
/// </summary>
internal sealed class Texts
{
    private readonly CultureInfo _culture;
    private static Dictionary<string, string>? _keyByFrench;

    public Texts(string lang) => _culture = CultureInfo.GetCultureInfo(lang == "en" ? "en-US" : "fr-FR");

    private static Dictionary<string, string> KeyByFrench
    {
        get
        {
            if (_keyByFrench is not null) return _keyByFrench;
            var map = new Dictionary<string, string>();
            var set = Strings.ResourceManager.GetResourceSet(CultureInfo.InvariantCulture, true, true)!;
            foreach (DictionaryEntry e in set)
                if (e.Value is string fr) map.TryAdd(fr, (string)e.Key);
            return _keyByFrench = map;
        }
    }

    /// <summary>Texte affiché dans la langue de la capture, à partir du texte français.</summary>
    public string this[string french]
        => KeyByFrench.TryGetValue(french, out var key)
            ? Strings.ResourceManager.GetString(key, _culture) ?? french
            : throw new KeyNotFoundException($"Texte absent de la table : « {french} »");

    /// <summary>Texte par clé.</summary>
    public string Key(string key) => Strings.ResourceManager.GetString(key, _culture) ?? key;
}
