using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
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

        Opened += async (_, _) => await LoadNotesAsync();
        // Fermeture pendant le téléchargement : on annule proprement.
        Closing += (_, _) =>
        {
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
            NotesBox.IsVisible = false;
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
    private Control Block(NoteBlock block, bool first)
    {
        var text = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            FontSize = 12.5,
            Foreground = Palette.Resource("TextPrimaryBrush"),
            Inlines = new InlineCollection(),
        };
        foreach (var span in block.Spans) text.Inlines.Add(Inline(span));

        if (block.Kind == NoteBlockKind.Heading)
        {
            text.FontWeight = FontWeight.SemiBold;
            text.FontSize = block.Level <= 1 ? 14 : 13;
            text.Margin = new Thickness(0, first ? 0 : block.Level <= 1 ? 14 : 10, 0, 4);
            return text;
        }
        if (block.Kind == NoteBlockKind.Paragraph)
        {
            text.Margin = new Thickness(0, 3, 0, 3);
            return text;
        }

        var bullet = new Grid { Margin = new Thickness(block.Level * 16, 2, 0, 2), ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        bullet.Children.Add(new TextBlock
        {
            Text = block.Level == 0 ? "•" : "◦",
            FontSize = 12.5,
            Foreground = Palette.Resource("TextSecondaryBrush"),
            Margin = new Thickness(0, 0, 8, 0),
        });
        Grid.SetColumn(text, 1);
        bullet.Children.Add(text);
        return bullet;
    }

    private Inline Inline(NoteSpan span)
    {
        if (span.Link is { } url)
        {
            // Avalonia n'a pas de lien en ligne : un petit texte cliquable, posé dans le fil du texte.
            var link = new TextBlock
            {
                Text = span.Text,
                FontSize = 12.5,
                FontWeight = span.Bold ? FontWeight.SemiBold : FontWeight.Normal,
                Foreground = Palette.Resource("AccentBrush"),
                TextDecorations = TextDecorations.Underline,
                Cursor = new Cursor(StandardCursorType.Hand),
            };
            ToolTip.SetTip(link, url);
            link.PointerPressed += async (_, _) => await OpenInBrowserAsync(url);
            return new InlineUIContainer(link);
        }

        var run = new Run(span.Text);
        if (span.Bold) run.FontWeight = FontWeight.SemiBold;
        if (span.Code)
        {
            run.FontFamily = new FontFamily("Menlo, Consolas, monospace");
            run.Background = Palette.Resource("SubtleFillBrush");
        }
        return run;
    }

    private async void ReleasePageLink_PointerPressed(object? sender, PointerPressedEventArgs e)
        => await OpenInBrowserAsync(ReleaseNotes.PageUrl(UpdateService.TargetVersion(_update)));

    private async Task OpenInBrowserAsync(string url)
    {
        try { await Launcher.LaunchUriAsync(new Uri(url)); }
        catch (Exception ex) { Log.Warning($"Ouverture de {url} impossible : {ex.Message}", "Mise à jour"); }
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
