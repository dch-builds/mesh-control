using System.Globalization;
using System.Text;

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
        + "  Memory usage: 43%               IPv4 address for eth0: 192.168.10.20\r\n\r\n"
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

        var output = Windows ? WindowsCommand(name, args, line) : UnixCommand(name, args);
        return output + Prompt();
    }

    // MARK: - Windows (cmd et PowerShell)

    private string WindowsCommand(string name, string args, string line)
    {
        var ps = _kind == ShellKind.PowerShell;
        switch (name)
        {
            case "cls" or "clear":
                return "\x1b[2J\x1b[H";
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
            case "ip" or "ifconfig":
                return "lo               UNKNOWN        127.0.0.1/8 ::1/128\r\n"
                     + $"eth0             UP             {LanIp}/24 fe80::5054:ff:fe12:3456/64\r\n";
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
                return $"PING {args.Split(' ')[^1]} (192.168.10.10) 56(84) bytes of data.\r\n"
                     + string.Concat(Enumerable.Range(1, 4).Select(i => $"64 bytes from 192.168.10.10: icmp_seq={i} ttl=64 time=0.{3 + i}1 ms\r\n"))
                     + "\r\n--- ping statistics ---\r\n4 packets transmitted, 4 received, 0% packet loss\r\n";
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
            _ => $"cat: {file}: No such file or directory\r\n",
        };
    }

    private string SystemCtl(string args)
    {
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
}
