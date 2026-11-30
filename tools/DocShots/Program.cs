using System;
using System.Collections.Generic;
using System.Diagnostics;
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
        string? outDir = null;
        var port = 443;
        var keep = false;
        var clips = false;
        var list = false;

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
                case "--clips":
                    clips = true;
                    break;
                case "--list":
                    list = true;
                    break;
            }
        }

        if (list)
        {
            if (clips)
            {
                foreach (var clip in Clips.All()) Console.WriteLine($"{clip.Name,-28} {clip.Description}");
                return 0;
            }
            foreach (var sc in Scenarios.All().Concat(Scenarios.TwoFactor()))
                Console.WriteLine($"{sc.Name,-28} {sc.Description}");
            Console.WriteLine($"{"first-run-server",-28} Premier lancement : adresse du serveur");
            Console.WriteLine($"{"login",-28} Écran de connexion");
            return 0;
        }

        outDir ??= clips ? Path.Combine(repoRoot, "docs", "media") : Path.Combine(repoRoot, "docs", "wiki", "images");
        var guard = new OcrGuard(repoRoot);
        var host = ResolveHost(port);
        var foreign = ForeignInstance(repoRoot);
        if (clips) return RunClips(langs, only, repoRoot, outDir, guard, host, port, foreign, keep);
        Console.WriteLine($"Captures dans {outDir}");
        Console.WriteLine($"Serveur affiché : {host} · contrôle OCR : {guard.TermCount} texte(s) interdit(s)");
        if (foreign is not null)
            Console.WriteLine($"Note : une autre instance de Mesh Control tourne ({foreign}) — la recherche rapide sera sautée.");
        Console.WriteLine("Ne touchez ni au clavier ni à la souris pendant la capture.");
        if (Native.SessionLocked())
            Console.WriteLine("Attention : la session Windows est verrouillée. Les scénarios qui demandent la souris, "
                              + "le clavier ou une capture d'écran (menus ouverts) seront refusés.");

        bool Wanted(Scenario sc) => only is null || only.Contains(sc.Name);
        var rejected = new List<string>();
        var failures = new List<string>();
        var skipped = new List<string>();
        foreach (var lang in langs)
        {
            Console.WriteLine($"\n== {lang.ToUpperInvariant()}");
            var mainScenarios = Scenarios.All().Where(Wanted).ToList();
            var twoFactorScenarios = Scenarios.TwoFactor().Where(Wanted).ToList();
            var firstRun = only is null || only.Contains("first-run-server") || only.Contains("login");
            var cast = new Cast(lang);
            // Fichiers inventés du volet « Ce poste » (double volet des fichiers).
            DemoLocalFolder.Prepare(lang);

            // Passe principale : premier lancement, connexion, puis les scénarios.
            if (mainScenarios.Count > 0 || firstRun)
            {
                var server = DemoServer.Start(repoRoot, lang, port);
                var settings = MainSettings(server, cast, lang);
                var app = AppInstance.Launch(repoRoot, Path.Combine(repoRoot, ".scratch", "docshots", lang), settings);
                var shot = NewShot(lang, outDir, repoRoot, guard, server, app, cast, foreign);
                var signedIn = true;
                try
                {
                    SignIn(shot, host, only);
                }
                catch (Exception ex)
                {
                    failures.Add($"{lang}/connexion : {ex.Message}");
                    Console.WriteLine($"  ! {lang} : connexion impossible — {ex.Message}");
                    signedIn = false;
                }

                if (signedIn) RunAll(shot, mainScenarios, lang, failures, skipped, keepLast: keep && lang == langs[^1] && twoFactorScenarios.Count == 0);
                rejected.AddRange(shot.Rejected);

                // --keep : l'application et le serveur restent ouverts pour inspection.
                var last = lang == langs[^1] && twoFactorScenarios.Count == 0;
                if (!keep || !last)
                {
                    app.Dispose();
                    server.Dispose();
                }
            }

            // Passe à deux facteurs : serveur qui exige un code, nouvelle instance
            // dont les réglages connaissent le serveur et le compte, pas le mot de passe.
            if (twoFactorScenarios.Count > 0)
            {
                Console.WriteLine($"-- {lang} : connexion à deux facteurs");
                var server = DemoServer.Start(repoRoot, lang, port, twoFactor: true);
                var settings = new Dictionary<string, object?>
                {
                    ["Host"] = host,
                    ["Username"] = cast.User,
                    ["AllowSelfSigned"] = true,
                    ["Language"] = lang,
                    ["CheckForUpdates"] = false,
                    ["UseTabbedSessions"] = false,
                };
                var app = AppInstance.Launch(repoRoot, Path.Combine(repoRoot, ".scratch", "docshots", lang + "-2fa"), settings);
                var shot = NewShot(lang, outDir, repoRoot, guard, server, app, cast, foreign);
                RunAll(shot, twoFactorScenarios, lang, failures, skipped, keepLast: keep && lang == langs[^1]);
                rejected.AddRange(shot.Rejected);

                if (!keep || lang != langs[^1])
                {
                    app.Dispose();
                    server.Dispose();
                }
            }
        }

        Console.WriteLine();
        if (skipped.Count > 0)
        {
            Console.WriteLine($"{skipped.Count} scénario(s) sauté(s) :");
            foreach (var line in skipped) Console.WriteLine($"  - {line}");
        }
        if (failures.Count > 0) Console.WriteLine($"{failures.Count} scénario(s) en échec.");
        if (rejected.Count > 0)
        {
            Console.WriteLine($"{rejected.Count} image(s) REFUSÉE(S) par le contrôle d'anonymisation, mises à l'écart dans .scratch/docshots/rejected.");
            return 2;
        }
        return failures.Count > 0 ? 1 : 0;
    }

    /// <summary>
    /// Réglages de l'instance de la passe principale (et des animations) :
    /// premier lancement, favoris et récents inventés, dossier local neutre.
    /// </summary>
    private static Dictionary<string, object?> MainSettings(DemoServer server, Cast cast, string lang)
    {
        var nodes = server.Nodes();
        string IdOf(string frenchName)
            => nodes.FirstOrDefault(n => n.Name == cast.Machine(frenchName))?.Id
               ?? throw new InvalidOperationException($"Machine {cast.Machine(frenchName)} absente du serveur ({lang}).");

        return new Dictionary<string, object?>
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
            // Volet « Ce poste » des fichiers : un dossier neutre, hors du profil Windows.
            ["FilesLocalFolder"] = DemoLocalFolder.Root,
        };
    }

    /// <summary>
    /// Mode --clips : les animations des README, par langue. Chaque GIF passe
    /// le contrôle d'anonymisation et reçoit une planche contact à relire
    /// (.scratch/docshots/sheets). Le tournage s'arrête net si la session
    /// Windows se verrouille.
    /// </summary>
    private static int RunClips(List<string> langs, HashSet<string>? only, string repoRoot, string outDir, OcrGuard guard,
                                string host, int port, string? foreign, bool keep)
    {
        var clips = Clips.All().Where(c => only is null || only.Contains(c.Name)).ToList();
        if (clips.Count == 0)
        {
            Console.WriteLine("Aucune animation ne correspond à --only (voir --clips --list).");
            return 1;
        }

        var scratch = Path.Combine(repoRoot, ".scratch", "docshots");
        var rejectDir = Path.Combine(scratch, "rejected");
        Console.WriteLine($"Animations dans {outDir}");
        Console.WriteLine($"Serveur affiché : {host} · contrôle OCR : {guard.TermCount} texte(s) interdit(s)");
        if (foreign is not null)
            Console.WriteLine($"Note : une autre instance de Mesh Control tourne ({foreign}) — la recherche rapide sera sautée.");
        Console.WriteLine("Ne touchez ni au clavier ni à la souris pendant le tournage.");
        if (Native.SessionLocked())
        {
            Console.WriteLine("La session Windows est verrouillée : rien n'est tourné.");
            return 3;
        }

        var done = new List<string>();
        var failures = new List<string>();
        var skipped = new List<string>();
        var rejected = new List<string>();
        var locked = false;

        foreach (var lang in langs)
        {
            if (locked) break;
            Console.WriteLine($"\n== {lang.ToUpperInvariant()} (animations)");
            var cast = new Cast(lang);
            DemoLocalFolder.Prepare(lang);
            var server = DemoServer.Start(repoRoot, lang, port);
            var app = AppInstance.Launch(repoRoot, Path.Combine(scratch, lang + "-clips"), MainSettings(server, cast, lang));
            var shot = NewShot(lang, outDir, repoRoot, guard, server, app, cast, foreign);
            try
            {
                // Connexion sans capture fixe : aucun nom de scénario demandé.
                SignIn(shot, host, only: []);
                foreach (var clip in clips)
                {
                    if (Native.SessionLocked())
                    {
                        locked = true;
                        break;
                    }
                    var film = new Film(app.Ui.ProcessId, Path.Combine(scratch, "clips", lang, clip.Name));
                    try
                    {
                        clip.Run(shot, film);
                        if (!film.Rolled) throw new InvalidOperationException("rien n'a été enregistré");
                        if (film.Rolling) film.Cut();

                        var gif = Path.Combine(outDir, lang, clip.Name + ".gif");
                        var sheet = Path.Combine(scratch, "sheets", $"{lang}-{clip.Name}.png");
                        var output = film.Encode(gif, sheet);
                        var refused = film.Check(guard);
                        if (refused.Count > 0)
                        {
                            // Animation refusée : elle sort du dossier publié, avec les images en cause.
                            Directory.CreateDirectory(rejectDir);
                            var moved = Path.Combine(rejectDir, $"{lang}-{clip.Name}.gif");
                            File.Move(gif, moved, overwrite: true);
                            foreach (var frame in refused)
                                File.Copy(frame, Path.Combine(rejectDir, $"{lang}-{clip.Name}-{Path.GetFileName(frame)}"), overwrite: true);
                            rejected.Add(moved);
                            Console.WriteLine($"  ✗ {lang}/{clip.Name}.gif REFUSÉE : texte interdit sur {refused.Count} image(s) — mise à l'écart");
                            continue;
                        }
                        var line = $"{lang}/{clip.Name}.gif · {output.Seconds:0.0} s · {output.Width}×{output.Height} · "
                                   + $"{output.Bytes / 1048576.0:0.00} Mo · {film.Frames.Count} images distinctes"
                                   + (film.ScreenFallbacks > 0 ? $" · {film.ScreenFallbacks} copie(s) d'écran" : "");
                        done.Add(line);
                        Console.WriteLine($"  ✓ {line}");
                        Console.WriteLine($"    planche : {sheet}");
                    }
                    catch (ScenarioSkipped skip)
                    {
                        skipped.Add($"{lang}/{clip.Name} : {skip.Message}");
                        Console.WriteLine($"  – {lang}/{clip.Name} sauté : {skip.Message}");
                    }
                    catch (SessionLockedException)
                    {
                        locked = true;
                        Console.WriteLine($"  ! {lang}/{clip.Name} : session Windows verrouillée, tournage arrêté");
                    }
                    catch (Exception ex)
                    {
                        failures.Add($"{lang}/{clip.Name} : {ex.Message}");
                        Console.WriteLine($"  ! {lang}/{clip.Name} : {ex.Message}");
                    }
                    finally
                    {
                        film.Dispose();
                        if (!locked)
                        {
                            try { shot.Reset(); } catch { }
                        }
                    }
                    if (locked) break;
                }
            }
            catch (Exception ex)
            {
                failures.Add($"{lang}/connexion : {ex.Message}");
                Console.WriteLine($"  ! {lang} : connexion impossible — {ex.Message}");
            }
            finally
            {
                if (!keep || lang != langs[^1])
                {
                    app.Dispose();
                    server.Dispose();
                }
            }
        }

        Console.WriteLine();
        Console.WriteLine($"{done.Count} animation(s) produite(s).");
        if (skipped.Count > 0)
        {
            Console.WriteLine($"{skipped.Count} animation(s) sautée(s) :");
            foreach (var line in skipped) Console.WriteLine($"  - {line}");
        }
        if (failures.Count > 0) Console.WriteLine($"{failures.Count} animation(s) en échec.");
        if (locked)
        {
            Console.WriteLine("Session Windows verrouillée : tournage arrêté avant la fin.");
            return 3;
        }
        if (rejected.Count > 0)
        {
            Console.WriteLine($"{rejected.Count} animation(s) REFUSÉE(S) par le contrôle d'anonymisation, mises à l'écart dans .scratch/docshots/rejected.");
            return 2;
        }
        return failures.Count > 0 ? 1 : 0;
    }

    private static Shot NewShot(string lang, string outDir, string repoRoot, OcrGuard guard, DemoServer server,
                                AppInstance app, Cast cast, string? foreign)
    {
        Ui.KeyboardTarget = app.Ui.ProcessId;
        return new Shot
        {
            Lang = lang,
            OutDir = outDir,
            RejectDir = Path.Combine(repoRoot, ".scratch", "docshots", "rejected"),
            Guard = guard,
            Server = server,
            App = app,
            T = new Texts(lang),
            Cast = cast,
            ForeignInstance = foreign,
        };
    }

    /// <param name="keepLast">--keep : le dernier scénario reste en l'état, fenêtres ouvertes, pour inspection.</param>
    private static void RunAll(Shot shot, List<Scenario> scenarios, string lang, List<string> failures, List<string> skipped,
                               bool keepLast = false)
    {
        foreach (var scenario in scenarios)
        {
            try
            {
                scenario.Run(shot);
            }
            catch (ScenarioSkipped skip)
            {
                skipped.Add($"{lang}/{scenario.Name} : {skip.Message}");
                Console.WriteLine($"  – {lang}/{scenario.Name} sauté : {skip.Message}");
            }
            catch (Exception ex)
            {
                failures.Add($"{lang}/{scenario.Name} : {ex.Message}");
                Console.WriteLine($"  ! {lang}/{scenario.Name} : {ex.Message}");
            }
            finally
            {
                if (!(keepLast && scenario == scenarios[^1]))
                {
                    try { shot.Reset(); } catch { }
                }
            }
        }
    }

    /// <summary>
    /// Autre instance de Mesh Control sur ce poste, hors du dépôt : celle de
    /// l'utilisateur. Elle pourrait détenir le raccourci global de recherche
    /// rapide et ouvrirait alors SA palette, avec de vraies données. Rend son
    /// numéro de processus.
    /// </summary>
    internal static string? ForeignInstance(string repoRoot)
    {
        var prefix = repoRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        foreach (var p in Process.GetProcessesByName("Mesh Control"))
        {
            string? path = null;
            try { path = p.MainModule?.FileName; } catch { }
            if (path is not null && path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
            return $"processus {p.Id}";
        }
        return null;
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

        // Au démarrage, l'en-tête signale un raccourci global déjà pris par
        // une autre application (le texte disparaît ensuite à la connexion).
        var conflict = s.T.Key("App_HotkeyUnavailable").Split("{0}")[^1].Trim();
        s.HotkeyRegistered = !(Ui.ById(main, "SubtitleText")?.Current.Name ?? "").Contains(conflict);
        if (!s.HotkeyRegistered) Console.WriteLine("  Note : raccourci de recherche rapide signalé indisponible.");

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

    internal static string FindRepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "MeshControl.csproj"))) return dir.FullName;
        throw new InvalidOperationException("Racine du dépôt introuvable (MeshControl.csproj).");
    }
}
