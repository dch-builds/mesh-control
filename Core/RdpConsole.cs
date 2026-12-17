namespace MeshControl.Core;

/// <summary>
/// Rend la session Windows à l'écran de la machine quand une connexion RDP
/// passée par un tunnel se termine.
///
/// Sur un Windows de poste de travail, ouvrir une session RDP retire la session
/// à l'écran physique : la personne devant la machine se retrouve devant
/// l'écran de connexion. En quittant RDP, la session reste « déconnectée » et
/// l'écran ne revient pas de lui-même. On la renvoie donc vers la console avec
/// tscon, exécuté avec les droits de l'agent (SYSTEM), qui n'a pas besoin du
/// mot de passe.
///
/// Deux temps, par la fonction « Exécuter des commandes » du serveur :
/// 1. à la première connexion du client RDP, relever la session affichée à
///    l'écran et dire si elle était verrouillée ;
/// 2. après la dernière, la rendre à l'écran si elle est toujours déconnectée.
///
/// Le relevé est gardé sur la machine elle-même (%ProgramData%\MeshControl) :
/// le rétablissement fonctionne même lancé à la main plus tard. Une session
/// verrouillée au départ n'est pas renvoyée à l'écran, puisque tscon la
/// déverrouillerait : son utilisateur la retrouve en tapant son mot de passe,
/// Windows le reconnectant à sa session déconnectée.
/// </summary>
public static class RdpConsole
{
    /// <summary>Type de script « PowerShell » de l'action runcommands.</summary>
    private const int PowerShellScript = 2;

    /// <summary>Relève la session présente à l'écran, avant que RDP ne la prenne.</summary>
    public static Task SaveAsync(MeshServerConnection connection, string nodeId)
    {
        Log.Info($"RDP : relevé de la session à l'écran de {nodeId}");
        return connection.RunCommandsAsync(nodeId, PowerShellScript, SaveScript);
    }

    /// <summary>Rend la session relevée à l'écran de la machine.</summary>
    public static Task RestoreAsync(MeshServerConnection connection, string nodeId)
    {
        Log.Info($"RDP : retour de la session à l'écran de {nodeId}");
        return connection.RunCommandsAsync(nodeId, PowerShellScript, RestoreScript);
    }

    // Scripts envoyés tels quels à la machine (PowerShell, droits SYSTEM).
    // Un relevé ne remplace un relevé récent que si une session est ouverte à
    // l'écran : si RDP l'a déjà prise quand le script s'exécute, l'écran ne
    // montre plus que la page de connexion, et le relevé précédent reste bon.

    private const string Common = """
        $ErrorActionPreference = 'SilentlyContinue'
        $file = Join-Path (Join-Path $env:ProgramData 'MeshControl') 'rdp-console.txt'
        Add-Type -TypeDefinition @'
        using System;
        using System.Collections.Generic;
        using System.Runtime.InteropServices;
        public static class MeshControlWts {
            [DllImport("kernel32.dll")] public static extern uint WTSGetActiveConsoleSessionId();
            [DllImport("wtsapi32.dll")] static extern bool WTSEnumerateSessions(IntPtr server, int reserved, int version, out IntPtr info, out int count);
            [DllImport("wtsapi32.dll")] static extern void WTSFreeMemory(IntPtr memory);
            [StructLayout(LayoutKind.Sequential)] struct SessionInfo { public int Id; public IntPtr Station; public int State; }
            static List<int[]> All() {
                var list = new List<int[]>();
                IntPtr info; int count;
                if (!WTSEnumerateSessions(IntPtr.Zero, 0, 1, out info, out count)) return list;
                try {
                    int size = Marshal.SizeOf(typeof(SessionInfo));
                    for (int i = 0; i < count; i++) {
                        var s = (SessionInfo)Marshal.PtrToStructure(new IntPtr(info.ToInt64() + i * size), typeof(SessionInfo));
                        list.Add(new int[] { s.Id, s.State });
                    }
                } finally { WTSFreeMemory(info); }
                return list;
            }
            public static long Console() { return (long)WTSGetActiveConsoleSessionId(); }
            public static int State(int id) { foreach (var s in All()) if (s[0] == id) return s[1]; return -1; }
            public static int[] Disconnected() { var l = new List<int>(); foreach (var s in All()) if (s[1] == 4) l.Add(s[0]); return l.ToArray(); }
        }
        '@
        function Test-Desktop([long]$id) { [bool](Get-CimInstance Win32_Process -Filter "Name='explorer.exe' AND SessionId=$id" | Select-Object -First 1) }

        """;

    private const string SaveScript = Common + """
        $id = [MeshControlWts]::Console()
        if ($id -ge 4294967295 -or -not (Test-Desktop $id)) { exit }
        $locked = @(Get-Process -Name LogonUI | Where-Object { $_.SessionId -eq $id }).Count -gt 0
        New-Item -ItemType Directory -Force -Path (Split-Path $file) | Out-Null
        "$id;$([int]$locked);$([DateTime]::UtcNow.Ticks)" | Set-Content -Path $file -Encoding ASCII
        """;

    private const string RestoreScript = Common + """
        $target = $null
        $locked = $false
        if (Test-Path $file) {
            $parts = (Get-Content $file -Raw).Trim().Split(';')
            Remove-Item $file -Force
            $age = [DateTime]::UtcNow - [DateTime]::new([long]$parts[2], [DateTimeKind]::Utc)
            if ($age.TotalHours -lt 12) { $target = [int]$parts[0]; $locked = $parts[1] -eq '1' }
        }
        if ($null -eq $target) {
            $candidates = @([MeshControlWts]::Disconnected() | Where-Object { Test-Desktop $_ })
            if ($candidates.Count -eq 1) { $target = $candidates[0] }
        }
        if ($null -eq $target -or $locked) { exit }
        if ([MeshControlWts]::Console() -eq $target) { exit }
        if ([MeshControlWts]::State($target) -ne 4) { exit }
        $tscon = Join-Path $env:SystemRoot 'Sysnative\tscon.exe'
        if (-not (Test-Path $tscon)) { $tscon = Join-Path $env:SystemRoot 'System32\tscon.exe' }
        & $tscon $target /dest:console
        """;
}
