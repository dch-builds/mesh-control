using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace MeshControl.Core;

/// <summary>
/// Identifiants RDP que Windows a mémorisés (« Mémoriser mes informations »),
/// rangés dans le gestionnaire d'identifiants sous « TERMSRV/adresse ».
/// Seul le nom d'utilisateur est lu : Windows ne rend jamais le mot de passe.
/// </summary>
[SupportedOSPlatform("windows")]
public static class RdpCredentials
{
    /// <summary>
    /// Compte à proposer dans le fichier .rdp pour une adresse de tunnel.
    /// Rien si Windows a déjà des identifiants pour cette adresse : le client
    /// RDP les reprend seul. Sinon, le dernier compte mémorisé pour un tunnel
    /// (adresse 127.x), pour ne pas laisser la demande vide.
    /// </summary>
    public static string? SuggestedUser(string host)
    {
        try
        {
            var saved = Enumerate("TERMSRV/127.*");
            if (saved.Any(c => string.Equals(c.Target, "TERMSRV/" + host, StringComparison.OrdinalIgnoreCase))) return null;
            return saved.Where(c => !string.IsNullOrWhiteSpace(c.User))
                        .OrderByDescending(c => c.Written)
                        .Select(c => c.User)
                        .FirstOrDefault();
        }
        catch (Exception ex)
        {
            Log.Warning($"Lecture des identifiants RDP mémorisés impossible : {ex.Message}");
            return null;
        }
    }

    private sealed record Saved(string Target, string? User, long Written);

    private static List<Saved> Enumerate(string filter)
    {
        var list = new List<Saved>();
        if (!CredEnumerate(filter, 0, out var count, out var array)) return list; // aucun : ERROR_NOT_FOUND
        try
        {
            for (var i = 0; i < count; i++)
            {
                var item = Marshal.PtrToStructure<Credential>(Marshal.ReadIntPtr(array, i * IntPtr.Size));
                list.Add(new Saved(item.TargetName ?? "", item.UserName, item.LastWritten));
            }
        }
        finally
        {
            CredFree(array);
        }
        return list;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct Credential
    {
        public int Flags;
        public int Type;
        public string? TargetName;
        public string? Comment;
        public long LastWritten;
        public int CredentialBlobSize;
        public IntPtr CredentialBlob;
        public int Persist;
        public int AttributeCount;
        public IntPtr Attributes;
        public string? TargetAlias;
        public string? UserName;
    }

    [DllImport("advapi32.dll", EntryPoint = "CredEnumerateW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredEnumerate(string filter, int flags, out int count, out IntPtr credentials);

    [DllImport("advapi32.dll")]
    private static extern void CredFree(IntPtr buffer);
}
