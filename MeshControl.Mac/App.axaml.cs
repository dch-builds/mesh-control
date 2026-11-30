using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using MeshControl.Core;

namespace MeshControl.Mac;

public partial class App : Application
{
    public static MacSettings Settings { get; } = MacSettings.Load();

    /// <summary>Fenêtre principale, même quand elle démarre masquée.</summary>
    public static MainWindow? Main { get; private set; }

    public override void Initialize()
    {
        // Langue et palette d'abord : les fenêtres y puisent leurs textes et
        // leurs couleurs à leur chargement.
        UiLanguage.Apply(Settings.Language);
        Palette.Apply(this, Settings.DarkMode);
        Palette.ApplyDensity(this, Settings.ListDensity);
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        CertificateTrust.Initialize(Settings);
        Log.MinimumLevel = Settings.VerboseLogging ? LogLevel.Debug : LogLevel.Info;
        Log.StartSession(typeof(App).Assembly.GetName().Version?.ToString(3) ?? "?");
        HandleUnexpectedErrors();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // L'application vit dans la barre des menus : fermer la fenêtre ne
            // la quitte pas (voir MainWindow.MenuBar.cs).
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var main = new MainWindow();
            Main = main;
            if (MainWindow.ShouldStartHidden()) main.StartHidden();
            else desktop.MainWindow = main;
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// Comme la version Windows (App.xaml.cs) : une erreur imprévue est
    /// journalisée intégralement mais présentée simplement, et l'application
    /// reste ouverte. Sans ce filet, la moindre exception dans un gestionnaire
    /// d'évènement fermait l'application sans laisser de trace.
    /// </summary>
    private static void HandleUnexpectedErrors()
    {
        Dispatcher.UIThread.UnhandledException += (_, args) =>
        {
            Log.Error("Exception non gérée (thread UI)", args.Exception);
            ShowFriendlyError(args.Exception);
            args.Handled = true;   // empêche la fermeture de l'application
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
                Log.Error("Exception non gérée (thread de fond)", ex);
            else
                Log.Error($"Exception non gérée non typée : {args.ExceptionObject}");
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            args.SetObserved();
            Log.Error("Exception de tâche non observée", args.Exception);
        };
    }

    private static bool _showingError;

    private static void ShowFriendlyError(Exception exception)
    {
        // Une erreur qui se répète (à chaque rafraîchissement, par exemple) ne
        // doit pas empiler les fenêtres : une seule à la fois.
        if (_showingError) return;
        var text = string.Format(Strings.App_UnexpectedError, exception.Message, Log.Folder);

        // Une fenêtre visible pour porter le message ; à défaut (application
        // dans la barre des menus), une notification.
        var owner = (Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Windows
            .Where(w => w.IsVisible).OrderByDescending(w => w.IsActive).FirstOrDefault();
        if (owner is null)
        {
            SystemNotification.Show("Mesh Control", string.Format(Strings.App_UnexpectedErrorNotice, exception.Message));
            return;
        }

        _showingError = true;
        Dispatcher.UIThread.Post(async () =>
        {
            try { await Dialogs.InformAsync(owner, text); }
            catch (Exception ex) { Log.Error("Affichage d'une erreur impossible", ex); }
            finally { _showingError = false; }
        });
    }
}
