using Avalonia.Interactivity;
using MeshControl.Core;
using Velopack;

namespace MeshControl.Mac;

/// <summary>
/// Propose une mise à jour, la télécharge et l'applique (portage de
/// UI/UpdateWindow.xaml.cs). Velopack remplace l'application puis relance le
/// processus : une installation réussie ne revient jamais dans ce code.
/// </summary>
public partial class UpdateWindow : ChromeWindow
{
    private readonly UpdateInfo _update;
    private CancellationTokenSource? _cts;

    public UpdateWindow(UpdateInfo update)
    {
        _update = update;
        InitializeComponent();
        Title = Strings.Update_WindowTitle;

        HeadlineText.Text = string.Format(Strings.Update_Available, UpdateService.TargetVersion(update));
        VersionText.Text = string.Format(Strings.Update_VersionInfo, UpdateService.CurrentVersion,
                                         FormatSize(UpdateService.DownloadSize(update)));

        var notes = UpdateService.Notes(update);
        if (!string.IsNullOrWhiteSpace(notes))
        {
            NotesText.Text = notes.Trim();
            NotesBox.IsVisible = true;
        }

        // Fermeture pendant le téléchargement : on annule proprement.
        Closing += (_, _) =>
        {
            if (_cts is { IsCancellationRequested: false }) _cts.Cancel();
        };
    }

    /// <summary>Un paquet delta pèse souvent moins d'un mégaoctet : pas de « 0 Mo ».</summary>
    private static string FormatSize(long bytes)
        => bytes >= 1024 * 1024
            ? string.Format(Strings.Update_SizeMB, bytes / 1024.0 / 1024.0)
            : string.Format(Strings.Update_SizeKB, Math.Max(1, bytes / 1024));

    private void Later_Click(object? sender, RoutedEventArgs e) => Close(false);

    private async void Install_Click(object? sender, RoutedEventArgs e)
    {
        InstallButton.IsEnabled = false;
        LaterButton.Content = Strings.Common_Cancel;
        ErrorText.IsVisible = false;
        ProgressPanel.IsVisible = true;
        ProgressLabel.Text = Strings.Update_Downloading;

        _cts = new CancellationTokenSource();
        var progress = new Progress<double>(fraction =>
        {
            ProgressBarControl.Value = fraction;
            ProgressLabel.Text = string.Format(Strings.Update_DownloadingPercent, fraction * 100);
        });

        try
        {
            await UpdateService.DownloadAsync(_update, progress, _cts.Token);
            ProgressLabel.Text = Strings.Update_Installing;
            // Ne rend pas la main : le processus est remplacé par la nouvelle version.
            UpdateService.ApplyAndRestart(_update);
        }
        catch (OperationCanceledException)
        {
            ProgressPanel.IsVisible = false;
            InstallButton.IsEnabled = true;
            LaterButton.Content = Strings.Update_Later;
        }
        catch (Exception ex)
        {
            Log.Error($"Mise à jour impossible : {ex.Message}", ex, "Mise à jour");
            ProgressPanel.IsVisible = false;
            ErrorText.Text = string.Format(Strings.Update_Failed, ex.Message);
            ErrorText.IsVisible = true;
            InstallButton.IsEnabled = true;
            LaterButton.Content = Strings.Update_Later;
        }
        finally
        {
            _cts?.Dispose();
            _cts = null;
        }
    }
}
