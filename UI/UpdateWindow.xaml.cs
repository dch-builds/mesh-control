using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MeshControl.Core;
using Velopack;

namespace MeshControl.UI;

/// <summary>
/// Propose une mise à jour, la télécharge et l'applique.
///
/// Velopack remplace le dossier de l'application puis relance le processus : il
/// n'y a rien à fermer soi-même, et une installation réussie ne revient jamais
/// dans ce code.
/// </summary>
public partial class UpdateWindow : ChromeWindow
{
    private readonly UpdateInfo _update;
    private CancellationTokenSource? _cts;

    public UpdateWindow(UpdateInfo update)
    {
        _update = update;
        InitializeComponent();

        HeadlineText.Text = string.Format(Strings.Update_Available, UpdateService.TargetVersion(update));
        VersionText.Text = string.Format(Strings.Update_VersionInfo, UpdateService.CurrentVersion,
                                         FormatSize(UpdateService.DownloadSize(update)));

        Loaded += async (_, _) => await LoadNotesAsync();
        Closing += (_, args) =>
        {
            // Fermeture pendant le téléchargement : on annule proprement.
            if (_cts is { IsCancellationRequested: false }) _cts.Cancel();
            _notesCts.Cancel();
        };
    }

    // MARK: - Nouveautés

    private readonly CancellationTokenSource _notesCts = new();

    /// <summary>
    /// Nouveautés de chaque version depuis celle installée. Sans réponse de
    /// GitHub, les notes du paquet s'il y en a, sinon le seul lien vers la page.
    /// </summary>
    private async Task LoadNotesAsync()
    {
        var target = Version.TryParse(UpdateService.TargetVersion(_update), out var v) ? v : UpdateService.CurrentVersion;
        IReadOnlyList<ReleaseNote> notes;
        try { notes = await ReleaseNotes.FetchAsync(UpdateService.CurrentVersion, target, _notesCts.Token); }
        catch (OperationCanceledException) { return; }

        if (notes.Count == 0 && UpdateService.Notes(_update) is { Length: > 0 } packaged)
            notes = [new ReleaseNote(target, ReleaseNotes.Parse(packaged),
                                     ReleaseNotes.PageUrl(UpdateService.TargetVersion(_update)))];

        NotesPanel.Children.Clear();
        if (notes.Count == 0)
        {
            NotesBox.Visibility = Visibility.Collapsed;
            return;
        }

        foreach (var note in notes)
        {
            // Plusieurs versions d'un coup : chacune sous son numéro.
            if (notes.Count > 1)
                NotesPanel.Children.Add(Block(new NoteBlock(NoteBlockKind.Heading, 1,
                    [new NoteSpan(string.Format(Strings.Update_VersionHeading, note.Version))]), NotesPanel.Children.Count == 0));
            foreach (var block in note.Blocks)
                NotesPanel.Children.Add(Block(block, NotesPanel.Children.Count == 0));
        }
    }

    /// <summary>Un bloc des notes : titre, puce en retrait, ou paragraphe.</summary>
    private UIElement Block(NoteBlock block, bool first)
    {
        var text = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            FontSize = 12.5,
            Foreground = (Brush)FindResource("TextPrimaryBrush"),
        };
        foreach (var span in block.Spans) text.Inlines.Add(Inline(span));

        if (block.Kind == NoteBlockKind.Heading)
        {
            text.FontWeight = FontWeights.SemiBold;
            text.FontSize = block.Level <= 1 ? 14 : 13;
            text.Margin = new Thickness(0, first ? 0 : block.Level <= 1 ? 14 : 10, 0, 4);
            return text;
        }
        if (block.Kind == NoteBlockKind.Paragraph)
        {
            text.Margin = new Thickness(0, 3, 0, 3);
            return text;
        }

        var bullet = new Grid { Margin = new Thickness(block.Level * 16, 2, 0, 2) };
        bullet.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        bullet.ColumnDefinitions.Add(new ColumnDefinition());
        bullet.Children.Add(new TextBlock
        {
            Text = block.Level == 0 ? "•" : "◦",
            FontSize = 12.5,
            Foreground = (Brush)FindResource("TextSecondaryBrush"),
            Margin = new Thickness(0, 0, 8, 0),
        });
        Grid.SetColumn(text, 1);
        bullet.Children.Add(text);
        return bullet;
    }

    private System.Windows.Documents.Inline Inline(NoteSpan span)
    {
        var run = new System.Windows.Documents.Run(span.Text);
        if (span.Bold) run.FontWeight = FontWeights.SemiBold;
        if (span.Code)
        {
            run.FontFamily = new FontFamily("Consolas");
            run.Background = (Brush)FindResource("SubtleFillBrush");
        }
        if (span.Link is not { } url) return run;

        var link = new System.Windows.Documents.Hyperlink(run)
        {
            NavigateUri = new Uri(url),
            Foreground = (Brush)FindResource("AccentBrush"),
            ToolTip = url,
        };
        link.RequestNavigate += (_, e) => OpenInBrowser(e.Uri.AbsoluteUri);
        return link;
    }

    private void ReleasePageLink_Click(object sender, RoutedEventArgs e)
        => OpenInBrowser(ReleaseNotes.PageUrl(UpdateService.TargetVersion(_update)));

    private static void OpenInBrowser(string url)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (Exception ex) { Log.Warning($"Ouverture de {url} impossible : {ex.Message}", "Mise à jour"); }
    }

    /// <summary>
    /// Un paquet delta pèse souvent moins d'un mégaoctet : arrondir au mégaoctet
    /// afficherait « 0 Mo » pour une mise à jour bien réelle.
    /// </summary>
    private static string FormatSize(long bytes)
        => bytes >= 1024 * 1024
            ? string.Format(Strings.Update_SizeMB, bytes / 1024.0 / 1024.0)
            : string.Format(Strings.Update_SizeKB, Math.Max(1, bytes / 1024));

    private void Later_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private async void Install_Click(object sender, RoutedEventArgs e)
    {
        InstallButton.IsEnabled = false;
        LaterButton.Content = Strings.Common_Cancel;
        ErrorText.Visibility = Visibility.Collapsed;
        ProgressPanel.Visibility = Visibility.Visible;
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

            // Ne rend pas la main : le processus est remplacé par la nouvelle
            // version. Ce qui suit ne s'exécute qu'en cas d'échec.
            UpdateService.ApplyAndRestart(_update);
        }
        catch (OperationCanceledException)
        {
            // Annulation volontaire : on rétablit l'état initial.
            ProgressPanel.Visibility = Visibility.Collapsed;
            InstallButton.IsEnabled = true;
            LaterButton.Content = Strings.Update_Later;
        }
        catch (Exception ex)
        {
            Log.Error($"Mise à jour impossible : {ex.Message}", ex, "Mise à jour");
            ProgressPanel.Visibility = Visibility.Collapsed;
            ErrorText.Text = string.Format(Strings.Update_Failed, ex.Message);
            ErrorText.Visibility = Visibility.Visible;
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
