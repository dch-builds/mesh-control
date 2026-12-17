using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace MeshControl.DemoServer;

public enum ShellKind { Cmd, PowerShell, Bash, Zsh }

/// <summary>
/// Interpréteur de commandes simulé : édition de ligne, quelques commandes
/// courantes aux sorties inventées, navigation dans le système de fichiers
/// fictif de la machine. Juste de quoi produire des captures crédibles.
/// Les sorties de cmd et PowerShell viennent de la langue des données
/// (DemoData) ; celles de Linux et macOS sont en anglais, comme sur un vrai serveur.
/// </summary>
public sealed class FakeShell
{
    private readonly DemoNode _node;
    private readonly DemoState _state;
    private readonly DemoData _data;
    private readonly FakeFileSystem _fs;
    private readonly Func<string, Task> _write;
    private ShellKind _kind;
    private string _user;
    private bool _admin;
    private string _cwd;
    private readonly StringBuilder _line = new();
    private int _escape;              // 0 hors séquence, 1 après ESC, 2 dans « ESC [ … »
    private bool _lastWasCr;

    /// <summary>Connexion « login shell » : on attend d'abord l'identifiant puis le mot de passe.</summary>
    private enum LoginStep { None, User, Password }
    private LoginStep _login;

    /// <summary>La session doit se fermer (commande « exit »).</summary>
    public bool Exited { get; private set; }

    public FakeShell(DemoNode node, DemoState state, ShellKind kind, string user, bool admin,
                     Func<string, Task> write, bool loginPrompt = false)
    {
        _node = node;
        _state = state;
        _data = state.Data;
        _fs = state.FileSystemOf(node);
        _kind = kind;
        _user = user;
        _admin = admin;
        _write = write;
        _cwd = HomeDirectory();
        _login = loginPrompt ? LoginStep.User : LoginStep.None;
    }

    private string Host => _node.Name.ToLowerInvariant();
    private bool Windows => _kind is ShellKind.Cmd or ShellKind.PowerShell;

    private string HomeDirectory() => _kind switch
    {
        ShellKind.Cmd or ShellKind.PowerShell => _admin ? @"C:\Windows\System32" : $@"C:\Users\{_user}",
        ShellKind.Zsh => $"/Users/{_user}",
        _ => _admin ? "/root" : $"/home/{_user}",
    };

    // MARK: - Démarrage et invite

    public Task StartAsync()
    {
        if (_login == LoginStep.User)
            return _write($"\r\n{_node.OsDesc} {Host} tty1\r\n\r\n{Host} login: ");

        var banner = _kind switch
        {
            ShellKind.Cmd => _data.CmdBanner,
            ShellKind.PowerShell => _data.PowerShellBanner,
            ShellKind.Bash => Motd(),
            _ => Inv($"Last login: {DateTime.Now.AddHours(-20):ddd MMM d HH:mm:ss} on ttys000\r\n"),
        };
        return _write(banner + Prompt());
    }

    private string Motd() =>
        $"Welcome to {_node.OsDesc} (GNU/Linux 6.8.0-49-generic x86_64)\r\n\r\n"
        + "  System load:  0.08              Processes:             142\r\n"
        + "  Usage of /:   41.7% of 97.87GB   Users logged in:       1\r\n"
        + $"  Memory usage: 43%               IPv4 address for eth0: {LanIp}\r\n\r\n"
        + Inv($"Last login: {DateTime.Now.AddHours(-5):ddd MMM d HH:mm:ss yyyy} from 192.168.10.5\r\n");

    private string Prompt() => _kind switch
    {
        ShellKind.Cmd => $"{_cwd}>",
        ShellKind.PowerShell => $"PS {_cwd}> ",
        ShellKind.Zsh => $"{_user}@{_node.Name} {DisplayDir()} % ",
        _ => $"\x1b[01;32m{_user}@{Host}\x1b[00m:\x1b[01;34m{DisplayDir()}\x1b[00m{(_admin ? "#" : "$")} ",
    };

    private string DisplayDir()
    {
        var home = HomeDirectory();
        if (_cwd == home) return "~";
        return _cwd.StartsWith(home + "/") ? "~" + _cwd[home.Length..] : _cwd;
    }

    // MARK: - Saisie

    public async Task InputAsync(string text)
    {
        var echo = new StringBuilder();
        foreach (var ch in text)
        {
            // Séquences d'échappement (flèches, touches de fonction) : ignorées.
            if (_escape == 1) { _escape = ch == '[' || ch == 'O' ? 2 : 0; continue; }
            if (_escape == 2) { if (char.IsLetter(ch) || ch == '~') _escape = 0; continue; }

            switch (ch)
            {
                case '\x1b':
                    _escape = 1;
                    break;
                case '\n' when _lastWasCr:
                    break;
                case '\r':
                case '\n':
                    if (echo.Length > 0) { await _write(echo.ToString()); echo.Clear(); }
                    await _write("\r\n");
                    var command = _line.ToString();
                    _line.Clear();
                    await _write(Execute(command));
                    if (Exited) return;
                    break;
                case '\x7f':
                case '\b':
                    if (_line.Length > 0)
                    {
                        _line.Length--;
                        if (_login != LoginStep.Password) echo.Append("\b \b");
                    }
                    break;
                case '\x03':
                    _line.Clear();
                    echo.Append("^C\r\n").Append(_login == LoginStep.None ? Prompt() : "");
                    break;
                case '\x0c':
                    echo.Append("\x1b[2J\x1b[H").Append(Prompt()).Append(_line);
                    break;
                default:
                    if (!char.IsControl(ch))
                    {
                        _line.Append(ch);
                        if (_login != LoginStep.Password) echo.Append(ch);
                    }
                    break;
            }
            _lastWasCr = ch == '\r';
        }
        if (echo.Length > 0) await _write(echo.ToString());
    }

    // MARK: - Exécution

    private string Execute(string input)
    {
        if (_login == LoginStep.User)
        {
            _user = string.IsNullOrWhiteSpace(input) ? "admin" : input.Trim();
            _login = LoginStep.Password;
            return "Password: ";
        }
        if (_login == LoginStep.Password)
        {
            _login = LoginStep.None;
            _admin = _user == "root";
            _cwd = HomeDirectory();
            return "\r\n" + Motd() + Prompt();
        }

        var line = input.Trim();
        if (line.Length == 0) return Prompt();

        // « sudo commande » : on exécute la commande comme si de rien n'était.
        if (!Windows && line.StartsWith("sudo ")) line = line[5..].Trim();

        var space = line.IndexOf(' ');
        var name = (space < 0 ? line : line[..space]).ToLowerInvariant();
        var args = space < 0 ? "" : line[(space + 1)..].Trim();

        if (name is "exit" or "logout")
        {
            Exited = true;
            return "";
        }

        var output = Windows ? WindowsCommand(name, args, line) : UnixLine(line);
        return output + Prompt();
    }

    // MARK: - Ligne de commande Unix : suites et tubes

    /// <summary>
    /// Ligne Unix : commandes enchaînées (« a; b », « a &amp;&amp; b »), chacune
    /// pouvant passer par un tube vers head, tail, grep ou wc -l. Les
    /// redirections vers /dev/null sont ignorées. Juste de quoi jouer les
    /// commandes du menu « Commandes » du terminal.
    /// </summary>
    private string UnixLine(string line)
    {
        var output = new StringBuilder();
        foreach (var part in Regex.Split(line, @"\s*(?:;|&&)\s*").Where(p => p.Length > 0))
        {
            var stages = part.Split('|').Select(p => Regex.Replace(p, @"\s*\d?>\s*/dev/null", "").Trim()).ToArray();
            var first = stages[0].StartsWith("sudo ") ? stages[0][5..].Trim() : stages[0];
            var space = first.IndexOf(' ');
            var name = (space < 0 ? first : first[..space]).ToLowerInvariant();
            var args = space < 0 ? "" : first[(space + 1)..].Trim();
            var text = UnixCommand(name, args);
            foreach (var filter in stages.Skip(1)) text = Filter(text, filter);
            output.Append(text);
        }
        return output.ToString();
    }

    /// <summary>Filtre d'un tube : head, tail, grep, wc -l. Les autres laissent passer le texte.</summary>
    private static string Filter(string text, string filter)
    {
        var lines = text.Split("\r\n").ToList();
        if (lines.Count > 0 && lines[^1].Length == 0) lines.RemoveAt(lines.Count - 1);
        var words = filter.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return text;

        int Count(int fallback)
        {
            for (var i = 1; i < words.Length; i++)
            {
                if (words[i] == "-n" && i + 1 < words.Length && int.TryParse(words[i + 1], out var n)) return n;
                if (words[i].StartsWith('-') && int.TryParse(words[i][1..], out var m)) return m;
            }
            return fallback;
        }

        IEnumerable<string> result = words[0] switch
        {
            "head" => lines.Take(Count(10)),
            "tail" => lines.Skip(Math.Max(0, lines.Count - Count(10))),
            "grep" => lines.Where(l => words.Skip(1).LastOrDefault(w => !w.StartsWith('-')) is { } pattern
                                       && l.Contains(pattern.Trim('"', '\''),
                                                     words.Contains("-i") ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)),
            "wc" when words.Contains("-l") => [lines.Count.ToString(CultureInfo.InvariantCulture)],
            _ => lines,
        };
        var list = result.ToList();
        return list.Count == 0 ? "" : string.Join("\r\n", list) + "\r\n";
    }

    // MARK: - Windows (cmd et PowerShell)

    private string WindowsCommand(string name, string args, string line)
    {
        var ps = _kind == ShellKind.PowerShell;
        switch (name)
        {
            case "cls" or "clear":
                return "\x1b[2J\x1b[H";
            // Scripts de Mesh Control : retour de session RDP (la session 1 revient
            // à l'écran) ou activation du bureau à distance (réussie).
            case "powershell" or "powershell.exe" when _admin && args.Contains("-EncodedCommand", StringComparison.OrdinalIgnoreCase):
            {
                var enable = DecodedScript(args).Contains("-RDPON:", StringComparison.Ordinal);
                Console.WriteLine($"[terminal] {_node.Name} : script de Mesh Control exécuté en SYSTEM"
                                  + (enable ? " (activation du bureau à distance)" : " (retour de session)"));
                return (enable ? "MC-RDPON:OK:3389\r\n" : "\x1b[32mMC-RDP:OK:1\x1b[0m\r\n") + (ps ? "" : "\r\n");
            }
            case "hostname":
                return _node.Name + "\r\n" + (ps ? "" : "\r\n");
            case "whoami":
                return (_admin ? _data.WhoAmISystem : $"{_data.Domain.ToLowerInvariant()}\\{_user}") + "\r\n" + (ps ? "" : "\r\n");
            case "echo" or "write-output" or "write-host":
                return args.Trim('"', '\'') + "\r\n" + (ps ? "" : "\r\n");
            case "ver":
                return _data.VerOutput;
            case "ipconfig":
                return _data.IpConfig(LanIp);
            case "cd" or "chdir" or "set-location" or "sl":
                return ChangeDirectory(args) ?? (ps ? "" : "\r\n");
            case "dir" or "ls" or "gci" or "get-childitem":
                return ps ? PsListing() : CmdListing();
            case "ping" or "test-connection":
                return _data.Ping(string.IsNullOrEmpty(args) ? _data.DomainController : args.Split(' ')[^1]);
            case "gpupdate":
                return _data.GpUpdate;
            case "systeminfo":
                return _data.SystemInfo(_node.Name, _node.OsDesc.Split(" - ")[0], DateTime.Now.AddHours(-26));
            case "tasklist" or "get-process" or "gps":
                return ps ? PsProcesses() : TaskList();
            case "get-service" or "gsv":
                return Services(args);
            case "restart-service":
                return _data.RestartServiceWarning(ServiceLabel(args));
            case "get-date":
                return _data.GetDate(DateTime.Now);
            case "powershell":
                _kind = ShellKind.PowerShell;
                return _data.PowerShellBanner;
            default:
                var command = line.Split(' ')[0];
                return ps ? _data.PsNotRecognized(command) : _data.CmdNotRecognized(command);
        }
    }

    private string LanIp => $"192.168.10.{20 + DemoData.StableHash(_node.Name) % 200}";

    private string TaskList()
    {
        var sb = new StringBuilder(_data.TaskListHeader);
        foreach (var p in _state.ProcessesOf(_node))
        {
            var service = _data.IsServiceAccount(p.User);
            sb.Append(Local($"{Trunc(p.Cmd, 25),-25} {p.Pid,8} {(service ? "Services" : "Console"),-16} {(service ? 0 : 1),11} {(8 + p.Pid % 90) * 1024:N0} {_data.TaskListMemoryUnit}\r\n"));
        }
        return sb.Append("\r\n").ToString();
    }

    private string PsProcesses()
    {
        var sb = new StringBuilder("\r\nHandles  NPM(K)    PM(K)      WS(K)     CPU(s)     Id  SI ProcessName\r\n"
                                   + "-------  ------    -----      -----     ------     --  -- -----------\r\n");
        foreach (var p in _state.ProcessesOf(_node))
            sb.Append(Local($"{200 + p.Pid % 900,7} {10 + p.Pid % 40,7} {(2000 + p.Pid * 7 % 90000),8} {(4000 + p.Pid * 13 % 120000),10} {(p.Pid % 500) / 7.0,10:0.00} {p.Pid,6} {(_data.IsServiceAccount(p.User) ? 0 : 1),3} {Path.GetFileNameWithoutExtension(p.Cmd)}\r\n"));
        return sb.Append("\r\n").ToString();
    }

    /// <summary>Services Windows et leur état ; leur nom affiché dépend de la langue (DemoData.ServiceLabels).</summary>
    private static readonly (string Name, bool Running)[] WindowsServices =
    [
        ("BITS", true),
        ("Dhcp", true),
        ("Dnscache", true),
        ("EventLog", true),
        ("Mesh Agent", true),
        ("Spooler", true),
        ("W32Time", true),
        ("WinRM", false),
        ("wuauserv", true),
    ];

    private string ServiceLabel(string name) => _data.ServiceLabels.GetValueOrDefault(name.Trim()) ?? name;

    private string Services(string filter)
    {
        var sb = new StringBuilder("\r\nStatus   Name               DisplayName\r\n------   ----               -----------\r\n");
        foreach (var s in WindowsServices.Where(s => filter.Length == 0 || s.Name.Contains(filter.Trim(), StringComparison.OrdinalIgnoreCase)))
            sb.Append($"{(s.Running ? "Running" : "Stopped"),-8} {s.Name,-18} {ServiceLabel(s.Name)}\r\n");
        return sb.Append("\r\n").ToString();
    }

    private string CmdListing()
    {
        var dir = _fs.Resolve(ToFsPath(_cwd));
        var sb = new StringBuilder(_data.CmdDirHeader(_cwd[0], _cwd));
        if (dir is null) return sb.Append(_data.CmdFileNotFound).ToString();
        long total = 0;
        foreach (var e in dir.Children.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase))
        {
            sb.Append($"{_data.CmdDirDate(e.Modified)}    {(e.IsDirectory ? "<DIR>          " : Local($"{e.Size,14:N0} "))}{e.Name}\r\n");
            total += e.IsDirectory ? 0 : e.Size;
        }
        sb.Append(_data.CmdDirFooter(dir.Children.Count(e => !e.IsDirectory), total, dir.Children.Count(e => e.IsDirectory)));
        return sb.ToString();
    }

    private string PsListing()
    {
        var dir = _fs.Resolve(ToFsPath(_cwd));
        if (dir is null) return "";
        var sb = new StringBuilder(_data.PsDirHeader(_cwd));
        foreach (var e in dir.Children.OrderBy(e => !e.IsDirectory).ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase))
            sb.Append($"{(e.IsDirectory ? "d-----" : "-a----"),-6} {_data.PsDirDate(e.Modified),24} {(e.IsDirectory ? "" : e.Size.ToString(CultureInfo.InvariantCulture)),14} {(e.IsDirectory ? $"\x1b[44;1m{e.Name}\x1b[0m" : e.Name)}\r\n");
        return sb.Append("\r\n\r\n").ToString();
    }

    // MARK: - Unix (bash, zsh)

    private string UnixCommand(string name, string args)
    {
        switch (name)
        {
            case "clear":
                return "\x1b[2J\x1b[H";
            case "hostname":
                return (_kind == ShellKind.Zsh ? _node.Name : Host) + "\r\n";
            case "whoami":
                return _user + "\r\n";
            case "id":
                return _admin ? "uid=0(root) gid=0(root) groups=0(root)\r\n"
                              : $"uid=1000({_user}) gid=1000({_user}) groups=1000({_user}),27(sudo)\r\n";
            case "pwd":
                return _cwd + "\r\n";
            case "echo":
                return args.Trim('"', '\'') + "\r\n";
            case "uname":
                return _kind == ShellKind.Zsh
                    ? "Darwin\r\n"
                    : args.Contains('a') ? $"Linux {Host} 6.8.0-49-generic #49-Ubuntu SMP PREEMPT_DYNAMIC x86_64 GNU/Linux\r\n" : "Linux\r\n";
            case "uptime":
                return $" {DateTime.Now:HH:mm:ss} up 23 days,  4:12,  1 user,  load average: 0.08, 0.11, 0.09\r\n";
            case "df":
                return "Filesystem      Size  Used Avail Use% Mounted on\r\n"
                     + "/dev/sda2        98G   41G   57G  42% /\r\n"
                     + (_node.Name.Contains("BACKUP") ? "/dev/sdb1       3.7T  2.2T  1.5T  60% /var/backups\r\n" : "")
                     + "tmpfs           1.6G  1.2M  1.6G   1% /run\r\n";
            case "free":
                return "               total        used        free      shared  buff/cache   available\r\n"
                     + "Mem:            15Gi       6.4Gi       2.1Gi       112Mi       7.3Gi       9.2Gi\r\n"
                     + "Swap:          4.0Gi          0B       4.0Gi\r\n";
            case "ip" when args.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() is "route" or "r":
                return "default via 192.168.10.1 dev eth0 proto static\r\n"
                     + $"192.168.10.0/24 dev eth0 proto kernel scope link src {LanIp}\r\n";
            case "ip" or "ifconfig":
                return "lo               UNKNOWN        127.0.0.1/8 ::1/128\r\n"
                     + $"eth0             UP             {LanIp}/24 fe80::5054:ff:fe12:3456/64\r\n";
            case "ps":
                return Ps(args);
            case "who":
                return Inv($"admin    pts/0        {DateTime.Now.AddMinutes(-47):yyyy-MM-dd HH:mm} (192.168.10.5)\r\n");
            case "ss":
                return ListeningSockets();
            case "getent":
                return args.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() is { } hostName
                    ? $"142.250.179.68  {hostName}\r\n" : "";
            case "journalctl":
                return args.Contains("--vacuum") ? "Vacuuming done, freed 0B of archived journals from /var/log/journal.\r\n"
                                                 : JournalErrors();
            case "cd":
                return ChangeDirectory(args) ?? "";
            case "ls" or "ll":
                return UnixListing(name == "ll" || args.Contains('l'), args.Contains('a'));
            case "cat":
                return Cat(args);
            case "systemctl":
                return SystemCtl(args);
            case "apt" or "apt-get":
                return args.StartsWith("update")
                    ? "Hit:1 http://archive.ubuntu.com/ubuntu noble InRelease\r\nHit:2 http://security.ubuntu.com/ubuntu noble-security InRelease\r\n"
                      + "Reading package lists... Done\r\nBuilding dependency tree... Done\r\nAll packages are up to date.\r\n"
                    : "Reading package lists... Done\r\n0 upgraded, 0 newly installed, 0 to remove and 0 not upgraded.\r\n";
            case "sw_vers":
                return "ProductName:\t\tmacOS\r\nProductVersion:\t\t15.1\r\nBuildVersion:\t\t24B83\r\n";
            case "ping":
            {
                var target = args.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? _data.DomainController;
                var remote = System.Net.IPAddress.TryParse(target, out _) && !target.StartsWith("192.168.");
                var ip = System.Net.IPAddress.TryParse(target, out _) ? target : "192.168.10.10";
                return $"PING {target} ({ip}) 56(84) bytes of data.\r\n"
                     + string.Concat(Enumerable.Range(1, 4).Select(i => remote
                           ? $"64 bytes from {ip}: icmp_seq={i} ttl=117 time=1{1 + i % 3}.{4 + i} ms\r\n"
                           : $"64 bytes from {ip}: icmp_seq={i} ttl=64 time=0.{3 + i}1 ms\r\n"))
                     + $"\r\n--- {target} ping statistics ---\r\n4 packets transmitted, 4 received, 0% packet loss, time 3005ms\r\n";
            }
            default:
                return _kind == ShellKind.Zsh ? $"zsh: command not found: {name}\r\n" : $"{name}: command not found\r\n";
        }
    }

    private string UnixListing(bool longFormat, bool all)
    {
        var dir = _fs.Resolve(_cwd);
        if (dir is null) return "";
        var entries = dir.Children.OrderBy(e => e.Name, StringComparer.Ordinal).ToList();
        string Name(FsEntry e) => e.IsDirectory ? $"\x1b[01;34m{e.Name}\x1b[0m" : e.Name.EndsWith(".sh") ? $"\x1b[01;32m{e.Name}\x1b[0m" : e.Name;

        if (!longFormat)
            return entries.Count == 0 ? "" : string.Join("  ", entries.Select(Name)) + "\r\n";

        var owner = _cwd.StartsWith("/home") ? _user : "root";
        var sb = new StringBuilder($"total {entries.Sum(e => e.Size) / 1024 + 8}\r\n");
        if (all) sb.Append(Inv($"drwxr-xr-x  5 {owner} {owner}  4096 {DateTime.Now:MMM dd HH:mm} \x1b[01;34m.\x1b[0m\r\n"));
        foreach (var e in entries)
            sb.Append(Inv($"{(e.IsDirectory ? "drwxr-xr-x" : e.Name.EndsWith(".sh") ? "-rwxr-xr-x" : "-rw-r--r--")}  1 {owner} {owner} {(e.IsDirectory ? 4096 : e.Size),10} {e.Modified:MMM dd HH:mm} {Name(e)}\r\n"));
        return sb.ToString();
    }

    private string Cat(string args)
    {
        var file = args.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? "";
        return file switch
        {
            "/etc/hostname" => Host + "\r\n",
            "notes.txt" => _data.LinuxNotes,
            "/etc/hosts" => $"127.0.0.1 localhost\r\n127.0.1.1 {Host}\r\n"
                            + $"192.168.10.10 {_data.DomainController}.{_data.DnsDomain} {_data.DomainController}\r\n",
            "/etc/os-release" => OsRelease(),
            _ => $"cat: {file}: No such file or directory\r\n",
        };
    }

    /// <summary>Fichier /etc/os-release de la distribution de la machine.</summary>
    private string OsRelease()
    {
        if (_node.OsDesc.Contains("Debian"))
            return "PRETTY_NAME=\"Debian GNU/Linux 12 (bookworm)\"\r\nNAME=\"Debian GNU/Linux\"\r\nVERSION_ID=\"12\"\r\n"
                 + "VERSION=\"12 (bookworm)\"\r\nVERSION_CODENAME=bookworm\r\nID=debian\r\nHOME_URL=\"https://www.debian.org/\"\r\n";
        var (version, codename, name) = _node.OsDesc.Contains("22.04")
            ? ("22.04", "jammy", "Jammy Jellyfish")
            : ("24.04", "noble", "Noble Numbat");
        var pretty = _node.OsDesc;
        return $"PRETTY_NAME=\"{pretty}\"\r\nNAME=\"Ubuntu\"\r\nVERSION_ID=\"{version}\"\r\n"
             + $"VERSION=\"{pretty["Ubuntu ".Length..].Replace(" LTS", "")} LTS ({name})\"\r\nVERSION_CODENAME={codename}\r\n"
             + "ID=ubuntu\r\nID_LIKE=debian\r\nHOME_URL=\"https://www.ubuntu.com/\"\r\n";
    }

    // MARK: - Processus, ports, journal (Linux)

    /// <summary>
    /// Mémoire et ligne de commande d'un processus Linux de DemoProcesses :
    /// taille résidente et virtuelle (Ko), temps processeur cumulé, état.
    /// </summary>
    private static readonly Dictionary<string, (int Rss, int Vsz, string Time, string Stat, string Command)> LinuxProcesses = new()
    {
        ["systemd"] = (13_208, 22_516, "0:41", "Ss", "/sbin/init"),
        ["systemd-journald"] = (31_744, 50_740, "0:18", "S<s", "/usr/lib/systemd/systemd-journald"),
        ["systemd-udevd"] = (8_012, 25_968, "0:03", "Ss", "/usr/lib/systemd/systemd-udevd"),
        ["cron"] = (2_816, 7_196, "0:02", "Ss", "/usr/sbin/cron -f -P"),
        ["rsyslogd"] = (5_632, 222_508, "0:07", "Ssl", "/usr/sbin/rsyslogd -n -iNONE"),
        ["sshd"] = (9_088, 12_020, "0:00", "Ss", "sshd: /usr/sbin/sshd -D [listener] 0 of 10-100 startups"),
        ["meshagent"] = (27_648, 291_036, "12:07", "Ssl", "/usr/local/mesh_services/meshagent/meshagent"),
        ["nginx: master process"] = (2_420, 55_204, "0:00", "Ss", "nginx: master process /usr/sbin/nginx -g daemon on; master_process on;"),
        ["nginx: worker process"] = (9_876, 56_660, "2:16", "S", "nginx: worker process"),
        ["php-fpm8.3"] = (48_212, 275_340, "4:52", "S", "php-fpm: pool www"),
        ["rsync"] = (3_412, 18_104, "1:40", "S", "rsync -aH --delete /srv/ /var/backups/srv/"),
        ["borg"] = (112_640, 289_996, "9:31", "S", "/usr/bin/python3 /usr/bin/borg create --stats ::{now}"),
        ["bash"] = (5_376, 8_956, "0:00", "Ss", "-bash"),
    };

    /// <summary>Services de base d'un serveur Ubuntu ou Debian, absents de la fenêtre Processus.</summary>
    private static readonly (string User, int Pid, int Rss, int Vsz, string Time, string Stat, string Command)[] LinuxBase =
    [
        ("root", 288, 27_392, 289_412, "1:02", "SLsl", "/sbin/multipathd -d -s"),
        ("systemd+", 590, 7_168, 91_020, "0:01", "Ssl", "/usr/lib/systemd/systemd-timesyncd"),
        ("systemd+", 598, 9_216, 19_368, "0:04", "Ss", "/usr/lib/systemd/systemd-networkd"),
        ("systemd+", 612, 13_056, 21_652, "0:06", "Ss", "/usr/lib/systemd/systemd-resolved"),
        ("message+", 704, 5_120, 9_816, "0:01", "Ss", "@dbus-daemon --system --address=systemd: --nofork --nopidfile --systemd-activation --syslog-only"),
        ("polkitd", 731, 8_448, 308_160, "0:00", "Ssl", "/usr/lib/polkit-1/polkitd --no-debug"),
        ("root", 742, 7_552, 17_960, "0:01", "Ss", "/usr/lib/systemd/systemd-logind"),
        ("root", 755, 34_816, 1_953_316, "0:57", "Ssl", "/usr/lib/snapd/snapd"),
        ("root", 811, 21_504, 107_268, "0:00", "Ss", "/usr/bin/python3 /usr/bin/networkd-dispatcher --run-startup-triggers"),
    ];

    /// <summary>« ps aux » (trié par mémoire avec --sort=-%mem) : processus de la machine et services de base.</summary>
    private string Ps(string args)
    {
        const double totalKb = 16_323_584;   // 15,6 Gio, comme « free -h »
        var boot = DateTime.Now.AddDays(-23);
        var rows = new List<(string User, int Pid, double Cpu, int Rss, int Vsz, string Tty, string Stat, string Start, string Time, string Command)>();

        foreach (var p in _state.ProcessesOf(_node))
        {
            if (!LinuxProcesses.TryGetValue(p.Cmd, out var info)) info = (4_096, 12_288, "0:00", "S", p.Cmd);
            var shell = p.Cmd == "bash";
            rows.Add((p.User.Length > 8 ? p.User[..7] + "+" : p.User, p.Pid, (p.Pid % 7) / 10.0, info.Rss, info.Vsz,
                      shell ? "pts/0" : "?", info.Stat, shell ? Inv($"{DateTime.Now.AddMinutes(-47):HH:mm}") : Inv($"{boot:MMMdd}"),
                      info.Time, info.Command));
        }
        // snapd n'existe que sur Ubuntu.
        foreach (var b in LinuxBase.Where(b => _node.OsDesc.Contains("Ubuntu") || !b.Command.Contains("snapd")))
            rows.Add((b.User, b.Pid + (rows.Any(r => r.Pid == b.Pid) ? 1 : 0), 0.0, b.Rss, b.Vsz, "?", b.Stat,
                      Inv($"{boot:MMMdd}"), b.Time, b.Command));
        rows.Add((_user.Length > 8 ? _user[..7] + "+" : _user, 48_213, 0.0, 4_224, 11_312, "pts/0", "R+",
                  Inv($"{DateTime.Now:HH:mm}"), "0:00", "ps " + args.Split('|')[0].Trim()));

        IEnumerable<(string User, int Pid, double Cpu, int Rss, int Vsz, string Tty, string Stat, string Start, string Time, string Command)> sorted
            = args.Contains("-%mem") || args.Contains("-rss") ? rows.OrderByDescending(r => r.Rss) : rows.OrderBy(r => r.Pid);

        var sb = new StringBuilder("USER         PID %CPU %MEM    VSZ   RSS TTY      STAT START   TIME COMMAND\r\n");
        foreach (var r in sorted)
            sb.Append(Inv($"{r.User,-8} {r.Pid,7} {r.Cpu,4:0.0} {r.Rss * 100 / totalKb,4:0.0} {r.Vsz,6} {r.Rss,5} {r.Tty,-8} {r.Stat,-4} {r.Start,-5} {r.Time,6} {r.Command}\r\n"));
        return sb.ToString();
    }

    /// <summary>« ss -tulpn » : ports en écoute (SSH partout, HTTP et HTTPS sur le serveur web).</summary>
    private string ListeningSockets()
    {
        var sb = new StringBuilder("Netid State  Recv-Q Send-Q      Local Address:Port   Peer Address:Port Process\r\n");
        sb.Append("udp   UNCONN 0      0           127.0.0.54:53          0.0.0.0:*     users:((\"systemd-resolve\",pid=612,fd=16))\r\n");
        sb.Append("udp   UNCONN 0      0        127.0.0.53%lo:53          0.0.0.0:*     users:((\"systemd-resolve\",pid=612,fd=14))\r\n");
        sb.Append("tcp   LISTEN 0      4096     127.0.0.53%lo:53          0.0.0.0:*     users:((\"systemd-resolve\",pid=612,fd=15))\r\n");
        if (_node.Name.Contains("WEB"))
        {
            var master = _state.ProcessesOf(_node).FirstOrDefault(p => p.Cmd.StartsWith("nginx: master"))?.Pid ?? 1187;
            sb.Append(Inv($"tcp   LISTEN 0      511           0.0.0.0:80          0.0.0.0:*     users:((\"nginx\",pid={master},fd=6))\r\n"));
            sb.Append(Inv($"tcp   LISTEN 0      511           0.0.0.0:443         0.0.0.0:*     users:((\"nginx\",pid={master},fd=7))\r\n"));
        }
        var sshd = _state.ProcessesOf(_node).FirstOrDefault(p => p.Cmd == "sshd")?.Pid ?? 1012;
        sb.Append(Inv($"tcp   LISTEN 0      4096                *:22                *:*     users:((\"sshd\",pid={sshd},fd=3),(\"systemd\",pid=1,fd=126))\r\n"));
        return sb.ToString();
    }

    /// <summary>« journalctl -p err -b » : deux avertissements ACPI bénins du démarrage, rien d'autre.</summary>
    private string JournalErrors()
    {
        var boot = DateTime.Now.AddDays(-23);
        return Inv($"{boot:MMM dd} 06:12:44 {Host} kernel: ACPI BIOS Error (bug): Could not resolve symbol [\\_SB.PC00.PEG1.PEGP], AE_NOT_FOUND (20230628/psargs-330)\r\n")
             + Inv($"{boot:MMM dd} 06:12:44 {Host} kernel: ACPI Error: Aborting method \\_SB.PC00.PEG1.PEGP._DSM due to previous error (AE_NOT_FOUND) (20230628/psparse-529)\r\n");
    }

    private string SystemCtl(string args)
    {
        if (args.Contains("--failed"))
            return "  UNIT LOAD ACTIVE SUB DESCRIPTION\r\n\r\n0 loaded units listed.\r\n";
        var unit = args.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? "nginx";
        if (!args.StartsWith("status")) return "";
        return $"\x1b[0;1;32m●\x1b[0m {unit}.service - A high performance web server and a reverse proxy server\r\n"
             + $"     Loaded: loaded (/usr/lib/systemd/system/{unit}.service; enabled; preset: enabled)\r\n"
             + Inv($"     Active: \x1b[0;1;32mactive (running)\x1b[0m since {DateTime.Now.AddDays(-23):ddd yyyy-MM-dd HH:mm:ss} CET; 3 weeks 2 days ago\r\n")
             + "       Docs: man:nginx(8)\r\n"
             + "   Main PID: 1187 (nginx)\r\n"
             + "      Tasks: 3 (limit: 19087)\r\n"
             + "     Memory: 6.2M (peak: 8.9M)\r\n"
             + "        CPU: 1min 12.402s\r\n";
    }

    // MARK: - Navigation

    /// <summary>Change de dossier ; renvoie un message d'erreur, ou null si tout va bien.</summary>
    private string? ChangeDirectory(string args)
    {
        var target = args.Trim().Trim('"');
        if (target.StartsWith("/d ", StringComparison.OrdinalIgnoreCase)) target = target[3..].Trim();
        if (target.Length == 0)
        {
            if (Windows) return _cwd + "\r\n\r\n";
            _cwd = HomeDirectory();
            return null;
        }

        string candidate;
        if (Windows)
        {
            candidate = target switch
            {
                ".." => _cwd.Count(c => c == '\\') <= 1 ? _cwd[..3] : _cwd[.._cwd.LastIndexOf('\\')],
                "\\" => _cwd[..3],
                _ when target.Length >= 2 && target[1] == ':' => target,
                _ => _cwd.TrimEnd('\\') + "\\" + target,
            };
            if (candidate.Length == 2) candidate += "\\";
            if (_fs.Resolve(ToFsPath(candidate)) is null)
                return _kind == ShellKind.PowerShell ? _data.PsPathNotFound(candidate) : _data.CmdPathNotFound;
        }
        else
        {
            candidate = target switch
            {
                "~" => HomeDirectory(),
                ".." => _cwd == "/" ? "/" : _cwd[.._cwd.LastIndexOf('/')] is { Length: > 0 } up ? up : "/",
                _ when target.StartsWith('/') => target,
                _ when target.StartsWith("~/") => HomeDirectory() + target[1..],
                _ => (_cwd == "/" ? "" : _cwd) + "/" + target,
            };
            candidate = candidate.Length > 1 ? candidate.TrimEnd('/') : candidate;
            if (_fs.Resolve(candidate) is null)
                return $"-bash: cd: {target}: No such file or directory\r\n";
        }
        _cwd = candidate;
        return null;
    }

    /// <summary>Dates des systèmes Unix : en anglais, comme sur un serveur réel.</summary>
    private static string Inv(FormattableString text) => FormattableString.Invariant(text);

    /// <summary>Nombres des sorties Windows : dans la culture de la langue des données.</summary>
    private string Local(FormattableString text) => text.ToString(_data.Culture);

    private static string ToFsPath(string windowsPath) => windowsPath.Replace('\\', '/');

    private static string Trunc(string s, int n) => s.Length <= n ? s : s[..n];

    /// <summary>Script passé à « powershell -EncodedCommand » (base64 d'UTF-16).</summary>
    private static string DecodedScript(string args)
    {
        var parts = args.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var at = Array.FindIndex(parts, p => p.Equals("-EncodedCommand", StringComparison.OrdinalIgnoreCase));
        if (at < 0 || at + 1 >= parts.Length) return "";
        try { return System.Text.Encoding.Unicode.GetString(Convert.FromBase64String(parts[at + 1])); }
        catch (FormatException) { return ""; }
    }
}
