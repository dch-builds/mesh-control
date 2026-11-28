using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Windows.Automation;

namespace MeshControl.DocShots;

/// <summary>
/// Robot de capture de la documentation.
///
///   dotnet run --project tools/DocShots -c Release -- [--lang fr|en|all] [--only nom1,nom2] [--list]
///
/// Pendant la capture, ne pas utiliser le clavier ni la souris : le robot
/// pilote les fenêtres et capture l'écran.
/// </summary>
internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Native.BecomeDpiAware();

        var langs = new List<string> { "fr", "en" };
        HashSet<string>? only = null;
        var repoRoot = FindRepoRoot();
        var outDir = Path.Combine(repoRoot, "docs", "wiki", "images");
        var port = 443;
        var keep = false;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--lang" when i + 1 < args.Length:
                    var l = args[++i];
                    langs = l == "all" ? ["fr", "en"] : [l];
                    break;
                case "--only" when i + 1 < args.Length:
                    only = args[++i].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();
                    break;
                case "--out" when i + 1 < args.Length:
                    outDir = Path.GetFullPath(args[++i]);
                    break;
                case "--port" when i + 1 < args.Length:
                    port = int.Parse(args[++i]);
                    break;
                case "--keep":
                    keep = true;
                    break;
                case "--list":
                    foreach (var sc in Scenarios.All()) Console.WriteLine($"{sc.Name,-28} {sc.Description}");
                    Console.WriteLine($"{"first-run-server",-28} Premier lancement : adresse du serveur");
                    Console.WriteLine($"{"login",-28} Écran de connexion");
                    return 0;
            }
        }

        var guard = new OcrGuard(repoRoot);
        var host = ResolveHost(port);
        Console.WriteLine($"Captures dans {outDir}");
        Console.WriteLine($"Serveur affiché : {host} · contrôle OCR : {guard.TermCount} texte(s) interdit(s)");
        Console.WriteLine("Ne touchez ni au clavier ni à la souris pendant la capture.");

        var rejected = new List<string>();
        var failures = new List<string>();
        foreach (var lang in langs)
        {
            Console.WriteLine($"\n== {lang.ToUpperInvariant()}");
            var server = DemoServer.Start(repoRoot, lang, port);
            var cast = new Cast(lang);
            var nodes = server.Nodes();
            string IdOf(string frenchName)
                => nodes.FirstOrDefault(n => n.Name == cast.Machine(frenchName))?.Id
                   ?? throw new InvalidOperationException($"Machine {cast.Machine(frenchName)} absente du serveur ({lang}).");

            var dataDir = Path.Combine(repoRoot, ".scratch", "docshots", lang);
            var settings = new Dictionary<string, object?>
            {
                ["Host"] = "",
                ["Username"] = "",
                ["Language"] = lang,
                ["CheckForUpdates"] = false,
                // Une fenêtre par session : la fenêtre à onglets n'expose pas le
                // contenu d'un onglet seul à UI Automation.
                ["UseTabbedSessions"] = false,
                ["FavoriteNodeIds"] = new[] { IdOf("COMPTA-01"), IdOf("SRV-FICHIERS"), IdOf("DIR-PORTABLE") },
                ["RecentNodeIds"] = new[] { IdOf("SRV-WEB01"), IdOf("COMPTA-02"), IdOf("PORTABLE-01") },
            };

            var app = AppInstance.Launch(repoRoot, dataDir, settings);
            Ui.KeyboardTarget = app.Ui.ProcessId;
            var shot = new Shot
            {
                Lang = lang,
                OutDir = outDir,
                RejectDir = Path.Combine(repoRoot, ".scratch", "docshots", "rejected"),
                Guard = guard,
                Server = server,
                App = app,
                T = new Texts(lang),
                Cast = cast,
            };

            try
            {
                SignIn(shot, host, only);
            }
            catch (Exception ex)
            {
                failures.Add($"{lang}/connexion : {ex.Message}");
                Console.WriteLine($"  ! {lang} : connexion impossible — {ex.Message}");
                app.Dispose();
                server.Dispose();
                continue;
            }

            foreach (var scenario in Scenarios.All().Where(sc => only is null || only.Contains(sc.Name)))
            {
                try
                {
                    scenario.Run(shot);
                }
                catch (Exception ex)
                {
                    failures.Add($"{lang}/{scenario.Name} : {ex.Message}");
                    Console.WriteLine($"  ! {lang}/{scenario.Name} : {ex.Message}");
                }
                finally
                {
                    try { shot.Reset(); } catch { }
                }
            }
            rejected.AddRange(shot.Rejected);

            // --keep : l'application et le serveur restent ouverts pour inspection.
            if (!keep || lang != langs[^1])
            {
                app.Dispose();
                server.Dispose();
            }
        }

        Console.WriteLine();
        if (failures.Count > 0) Console.WriteLine($"{failures.Count} scénario(s) en échec.");
        if (rejected.Count > 0)
        {
            Console.WriteLine($"{rejected.Count} image(s) REFUSÉE(S) par le contrôle d'anonymisation, mises à l'écart dans .scratch/docshots/rejected.");
            return 2;
        }
        return failures.Count > 0 ? 1 : 0;
    }

    /// <summary>
    /// Premier lancement : adresse du serveur, puis connexion. Deux captures
    /// en passant, puis attente de la liste des machines.
    /// </summary>
    private static void SignIn(Shot s, string host, HashSet<string>? only)
    {
        bool Wanted(string name) => only is null || only.Contains(name);
        var main = s.Main;
        s.Ui.Front(main);

        var hostBox = s.Ui.Get(main, "ServerHostBox");
        Ui.SetText(hostBox, host);
        var selfSigned = s.Ui.Get(main, "ServerSelfSignedCheck");
        if (((TogglePattern)selfSigned.GetCurrentPattern(TogglePattern.Pattern)).Current.ToggleState != ToggleState.On)
            Ui.Invoke(selfSigned);
        var next = s.Ui.Get(main, "ServerContinueButton");
        Ui.MouseAway();
        if (Wanted("first-run-server"))
            s.Save("first-run-server", main, marks: [new Highlight(hostBox, 1), new Highlight(selfSigned, 2), new Highlight(next, 3)]);
        Ui.Invoke(next);

        var user = s.Ui.Get(main, "UserBox");
        Ui.WaitUntil(() => !user.Current.IsOffscreen, "formulaire de connexion");
        Ui.SetText(user, s.Cast.User);
        // Mot de passe posé par UI Automation, sans clavier : rien ne peut
        // partir dans une autre fenêtre.
        Ui.SetText(s.Ui.Get(main, "PassBox"), s.Cast.Password);
        Ui.MouseAway();
        if (Wanted("login")) s.Save("login", main);
        Ui.Invoke(s.Ui.Get(main, "ConnectButton"));

        var list = s.Ui.Get(main, "DeviceList");
        Ui.WaitUntil(() => list.FindAll(TreeScope.Children, Condition.TrueCondition).Count > 5, "liste des machines", 30000);
        Thread.Sleep(1500);
    }

    /// <summary>
    /// Adresse affichée dans l'application : mesh.example.com si le fichier
    /// hosts la fait pointer vers ce poste, sinon localhost.
    /// </summary>
    private static string ResolveHost(int port)
    {
        var name = "mesh.example.com";
        try
        {
            if (Dns.GetHostAddresses(name).Any(IPAddress.IsLoopback))
                return port == 443 ? name : $"{name}:{port}";
        }
        catch { }
        Console.WriteLine("Note : mesh.example.com ne pointe pas vers ce poste (fichier hosts) — « localhost » sera affiché.");
        return port == 443 ? "localhost" : $"localhost:{port}";
    }

    private static string FindRepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "MeshControl.csproj"))) return dir.FullName;
        throw new InvalidOperationException("Racine du dépôt introuvable (MeshControl.csproj).");
    }
}
