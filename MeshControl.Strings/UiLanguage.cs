using System.Globalization;

namespace MeshControl;

/// <summary>
/// Langue de l'interface : français ou anglais.
///
/// Les textes vivent dans la table commune MeshControl.Strings/Strings.resx
/// (français) et Strings.en.resx (anglais), lue par la classe générée
/// <see cref="Strings"/>. La langue se choisit dans les réglages et s'applique
/// au démarrage, avant la première fenêtre : les textes du XAML sont lus au
/// chargement de chaque fenêtre, comme les couleurs du thème.
/// </summary>
public static class UiLanguage
{
    /// <summary>Valeur du réglage : suivre la langue du système.</summary>
    public const string Automatic = "";
    public const string French = "fr";
    public const string English = "en";

    /// <summary>Langue en vigueur depuis le démarrage : « fr » ou « en ».</summary>
    public static string Current { get; private set; } = French;

    /// <summary>
    /// Langue du système, relevée avant toute modification : le réglage
    /// « automatique » s'y réfère, même après qu'une langue a été imposée.
    /// </summary>
    private static readonly CultureInfo SystemCulture = CultureInfo.CurrentUICulture;

    /// <summary>Langue retenue pour un réglage donné (« », « fr » ou « en »).</summary>
    public static string Resolve(string? setting) => setting switch
    {
        French => French,
        English => English,
        _ => SystemCulture.TwoLetterISOLanguageName == French ? French : English,
    };

    /// <summary>
    /// Applique la langue à toute l'application. À appeler une seule fois, au
    /// démarrage, avant la création de la première fenêtre.
    ///
    /// Seule la langue des textes change (CurrentUICulture) : les formats de
    /// nombres et de dates restent ceux du système, que l'utilisateur a choisis.
    /// </summary>
    public static void Apply(string? setting)
    {
        Current = Resolve(setting);
        var culture = CultureInfo.GetCultureInfo(Current == French ? "fr-FR" : "en-US");
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentUICulture = culture;
        Strings.Culture = culture;
    }
}
