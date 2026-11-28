using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using MeshControl.DemoServer;

// Serveur MeshCentral de démonstration — données fictives uniquement.
//
//   dotnet run --project tools/DemoServer -- [--lang fr|en] [--port 443] [--2fa] [--full-admin] [--network]
//
// Voir tools/DemoServer/README.md.

var options = new DemoOptions();
for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--port" when i + 1 < args.Length:
            options.Port = int.Parse(args[++i]);
            break;
        case "--lang" when i + 1 < args.Length:
            switch (args[++i].ToLowerInvariant())
            {
                case "fr": options.Language = DemoLanguage.French; break;
                case "en": options.Language = DemoLanguage.English; break;
                default:
                    Console.Error.WriteLine($"Langue inconnue : {args[i]} (attendu : fr ou en).");
                    Environment.Exit(1);
                    break;
            }
            break;
        case "--2fa":
            options.RequireTwoFactor = true;
            break;
        case "--network":
            options.ListenOnNetwork = true;
            break;
        case "--full-admin":
            options.FullSiteAdmin = true;
            break;
    }
}

var state = new DemoState(options);
var certificate = DemoCertificate.LoadOrCreate();

var builder = WebApplication.CreateSlimBuilder();
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.WebHost.ConfigureKestrel(kestrel =>
{
    var address = options.ListenOnNetwork ? IPAddress.Any : IPAddress.Loopback;
    kestrel.Listen(address, options.Port, listen => listen.UseHttps(certificate));
});
builder.Services.AddSingleton(state);

var app = builder.Build();
app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(30) });

app.MapGet("/", () => Results.Content(
    "<!doctype html><meta charset=utf-8><title>Serveur de démonstration</title>"
    + "<p>Serveur MeshCentral de démonstration pour Mesh Control (données fictives).</p>",
    "text/html; charset=utf-8"));

app.Map("/control.ashx", async (HttpContext context, DemoState s) =>
{
    if (!context.WebSockets.IsWebSocketRequest) { context.Response.StatusCode = 400; return; }
    await ControlChannel.HandleAsync(context, s);
});

app.Map("/meshrelay.ashx", async (HttpContext context, DemoState s) =>
{
    if (!context.WebSockets.IsWebSocketRequest) { context.Response.StatusCode = 400; return; }
    await Relay.HandleAsync(context, s);
});

app.Map("/sshterminalrelay.ashx", async (HttpContext context, DemoState s) =>
{
    if (!context.WebSockets.IsWebSocketRequest) { context.Response.StatusCode = 400; return; }
    await SshRelay.HandleAsync(context, s);
});

// Téléchargement direct d'un fichier de machine (devicefile.ashx) : contenu
// fictif de la taille annoncée dans la liste.
app.MapGet("/devicefile.ashx", (HttpContext context, DemoState s) =>
{
    var q = context.Request.Query;
    if (!s.RelayCookies.ContainsKey(q["c"].ToString())) return Results.StatusCode(403);
    var node = s.Nodes.FirstOrDefault(n => n.Id.EndsWith("/" + q["n"]));
    var path = q["f"].ToString();
    if (node is null) return Results.NotFound();

    var fs = s.FileSystemOf(node);
    var parts = FakeFileSystem.Split(path);
    if (parts.Count == 0) return Results.NotFound();
    var file = fs.Resolve(string.Join('/', parts.SkipLast(1)))?.Child(parts[^1]);
    if (file is null || file.IsDirectory) return Results.NotFound();

    var size = Math.Min(file.Size, 64L * 1024 * 1024);
    var content = new byte[size];
    var line = System.Text.Encoding.UTF8.GetBytes(s.Data.DownloadedFileLine);
    for (long i = 0; i < size; i++) content[i] = line[i % line.Length];
    return Results.File(content, "application/octet-stream", file.Name);
});

// Pilotage de la démonstration par le robot de capture : faire apparaître ou
// disparaître une machine, ouvrir la session d'un collègue…
app.MapGet("/demo/nodes", (DemoState s) =>
    Results.Json(s.Nodes.Select(n => new { n.Name, n.Id, n.Online, group = s.MeshOf(n).Name })));
app.MapPost("/demo/nodes/{name}/online", (string name, DemoState s) =>
    s.FindNode(name) is { } n ? Change(() => s.SetOnline(n, true)) : Results.NotFound());
app.MapPost("/demo/nodes/{name}/offline", (string name, DemoState s) =>
    s.FindNode(name) is { } n ? Change(() => s.SetOnline(n, false)) : Results.NotFound());
app.MapPost("/demo/nodes/{name}/sessions/{kind}/{user}", (string name, string kind, string user, DemoState s) =>
    s.FindNode(name) is { } n ? Change(() => { n.AddSession(kind, $"user//{user}"); s.SessionsChanged(n); }) : Results.NotFound());
app.MapDelete("/demo/nodes/{name}/sessions/{kind}/{user}", (string name, string kind, string user, DemoState s) =>
    s.FindNode(name) is { } n ? Change(() => { n.RemoveSession(kind, $"user//{user}"); s.SessionsChanged(n); }) : Results.NotFound());

Console.WriteLine($"Serveur de démonstration à l'écoute sur https://{(options.ListenOnNetwork ? "*" : "127.0.0.1")}:{options.Port}");
Console.WriteLine($"  Données : {(state.Data.Language == DemoLanguage.English ? "anglais (--lang en)" : "français (--lang fr)")}");
Console.WriteLine($"  Compte : {state.Data.Me.Name} / {DemoData.Password}"
                  + (options.RequireTwoFactor ? $"   (code à deux facteurs : {DemoData.TwoFactorCode})" : ""));
Console.WriteLine($"  Certificat auto-signé : {Convert.ToHexString(certificate.GetCertHash(HashAlgorithmName.SHA256))[..16]}…");
app.Run();

static IResult Change(Action action)
{
    action();
    return Results.Ok();
}

/// <summary>
/// Certificat auto-signé du serveur de démonstration, conservé à côté de
/// l'exécutable : Mesh Control retient le certificat à la première connexion
/// et refuserait un certificat régénéré à chaque lancement.
/// </summary>
static class DemoCertificate
{
    public static X509Certificate2 LoadOrCreate()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "demo-certificate.pfx");
        if (File.Exists(path))
            return X509CertificateLoader.LoadPkcs12FromFile(path, null, X509KeyStorageFlags.Exportable);

        using var key = RSA.Create(2048);
        var request = new CertificateRequest(
            $"CN={DemoData.ServerName}", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var san = new SubjectAlternativeNameBuilder();
        san.AddDnsName(DemoData.ServerName);
        san.AddDnsName("localhost");
        san.AddIpAddress(IPAddress.Loopback);
        san.AddIpAddress(IPAddress.IPv6Loopback);
        request.CertificateExtensions.Add(san.Build());
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(
            [new Oid("1.3.6.1.5.5.7.3.1")], critical: false));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(
            X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, critical: false));

        using var created = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(5));
        var pfx = created.Export(X509ContentType.Pfx);
        File.WriteAllBytes(path, pfx);
        return X509CertificateLoader.LoadPkcs12(pfx, null, X509KeyStorageFlags.Exportable);
    }
}
