using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MeshControl.Core;
using MeshControl.Files;

namespace MeshControl.Mac;

/// <summary>
/// Fichiers glissés depuis le Finder sur l'écran distant : ils partent vers la
/// machine, dans le dossier choisi (portage de Desktop/DesktopWindow.xaml.cs).
/// </summary>
public partial class DesktopWindow
{
    /// <summary>
    /// Fichiers en attente d'envoi, chacun avec son dossier d'arrivée. Un dépôt
    /// fait pendant un envoi s'ajoute à la file plutôt que d'ouvrir un second tunnel.
    /// </summary>
    private readonly Queue<(OutgoingFile File, string Root)> _dropQueue = new();
    private CancellationTokenSource? _dropCts;
    private bool _dropRunning;
    private int _dropIndex;
    private int _dropTotal;
    private string? _dropCurrentName;

    private void InitializeDrop()
    {
        DragDrop.SetAllowDrop(ScreenHost, true);
        DragDrop.AddDragOverHandler(ScreenHost, ScreenHost_DragOver);
        DragDrop.AddDragLeaveHandler(ScreenHost, (_, _) => DropOverlay.IsVisible = false);
        DragDrop.AddDropHandler(ScreenHost, ScreenHost_Drop);
        Closed += (_, _) => _dropCts?.Cancel();
    }

    private void ScreenHost_DragOver(object? sender, DragEventArgs e)
    {
        e.Handled = true;
        if (!e.DataTransfer.Contains(DataFormat.File))
        {
            e.DragEffects = DragDropEffects.None;
            return;
        }

        e.DragEffects = DragDropEffects.Copy;
        if (!DropOverlay.IsVisible)
        {
            DropDestinationText.Text = _dropRunning
                ? Strings.Desktop_DropJoinsUpload
                : Strings.Desktop_DropChooseFolder;
            DropOverlay.IsVisible = true;
        }
    }

    private async void ScreenHost_Drop(object? sender, DragEventArgs e)
    {
        DropOverlay.IsVisible = false;
        e.Handled = true;
        if (e.DataTransfer.TryGetFiles() is not { } items) return;
        var paths = items.Select(f => f.TryGetLocalPath()).OfType<string>().ToList();
        if (paths.Count == 0) return;

        // Hors du fil d'interface : un dossier peut compter des milliers de fichiers.
        var files = await Task.Run(() => paths
            .Select(OutgoingEntry.From)
            .OfType<OutgoingEntry>()
            .SelectMany(entry => entry.Files)
            .ToList());

        if (files.Count == 0)
        {
            ShowStatus(Strings.Desktop_NothingToSend);
            return;
        }

        var root = await new DropDestinationDialog(_connection, _node, DescribeFiles(files)).ShowDialog<string?>(Host);
        ScreenHost.Focus();
        if (root is null)
        {
            ShowStatus(Strings.Desktop_UploadCanceled);
            return;
        }

        foreach (var file in files) _dropQueue.Enqueue((file, root));
        _dropTotal += files.Count;

        if (_dropRunning)
        {
            UpdateDropStatus(null);
            return;
        }

        _dropCts = new CancellationTokenSource();
        TransferPanel.IsVisible = true;
        try
        {
            await RunDropQueueAsync(_dropCts.Token);
        }
        finally
        {
            _dropQueue.Clear();
            _dropTotal = 0;
            _dropIndex = 0;
            _dropCurrentName = null;
            _dropCts.Dispose();
            _dropCts = null;
            TransferPanel.IsVisible = false;
        }
    }

    /// <summary>« « rapport.pdf » · 1,2 Mo », ou « 3 fichiers · 12,4 Mo ».</summary>
    private static string DescribeFiles(IReadOnlyList<OutgoingFile> files)
    {
        var size = FileRow.FormatBytes(files.Sum(f => f.Size));
        return files.Count == 1
            ? string.Format(Strings.Desktop_DropSummaryOne, Path.GetFileName(files[0].LocalPath), size)
            : string.Format(Strings.Desktop_DropSummaryMany, files.Count, size);
    }

    private void CancelDrop_Click(object? sender, RoutedEventArgs e)
    {
        _dropCts?.Cancel();
        ScreenHost.Focus();
    }

    /// <summary>
    /// Envoie la file sur un tunnel de fichiers ouvert pour l'occasion, refermé
    /// une fois la file vide. Les dossiers glissés gardent leur arborescence.
    /// </summary>
    private async Task RunDropQueueAsync(CancellationToken ct)
    {
        _dropRunning = true;
        var sent = 0;
        var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var session = new FilesSession(_connection, _node, AvaloniaUiDispatcher.Instance);
        void OnProgress() => UpdateDropStatus(session.Transfer);
        session.TransferChanged += OnProgress;

        StatusTransfer.Text = Strings.Desktop_ConnectingForUpload;

        try
        {
            await session.StartAsync(listOnStart: false);
            if (session.State != FilesSessionState.Ready)
                throw new MeshException(session.CloseReason ?? Strings.Desktop_ConnectToMachineFailed);

            var ensured = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            while (_dropQueue.Count > 0)
            {
                ct.ThrowIfCancellationRequested();
                var (file, root) = _dropQueue.Dequeue();

                if (ensured.Add(root)) await session.EnsureDirectoryAsync(root, ct);
                var directory = root;
                foreach (var segment in file.RelativeDirectory)
                    directory = session.CombinePath(directory, segment);
                if (ensured.Add(directory)) await session.EnsureDirectoryAsync(directory, ct);

                _dropIndex++;
                _dropCurrentName = Path.GetFileName(file.LocalPath);
                UpdateDropStatus(null);

                await session.UploadAsync(file.LocalPath, directory, ct);
                sent++;
                roots.Add(root);
            }

            ShowStatus(DescribeReceived(sent, roots));
            Log.Info($"{sent} fichier(s) déposé(s) sur {_node.Name} ({string.Join(", ", roots)})", "Bureau");
        }
        catch (OperationCanceledException)
        {
            ShowStatus(sent switch
            {
                0 => Strings.Desktop_UploadCanceled,
                1 => string.Format(Strings.Desktop_UploadCanceledPartial_One, sent),
                _ => string.Format(Strings.Desktop_UploadCanceledPartial_Other, sent),
            });
        }
        catch (Exception ex)
        {
            Log.Warning($"Dépôt de fichiers sur {_node.Name} : {ex.Message}", "Bureau");
            ShowStatus(Strings.Desktop_UploadInterrupted);
            await Dialogs.InformAsync(Host, DescribeUploadFailure(_node.Name, sent, ex.Message));
        }
        finally
        {
            session.TransferChanged -= OnProgress;
            session.Stop();
            _dropRunning = false;
        }
    }

    /// <summary>« 3 fichiers reçus dans C:\Users\Public\Desktop », selon le nombre et les dossiers.</summary>
    private static string DescribeReceived(int sent, IReadOnlyCollection<string> roots) =>
        roots.Count == 1
            ? sent == 1
                ? string.Format(Strings.Desktop_FileReceivedIn, roots.First())
                : string.Format(Strings.Desktop_FilesReceivedIn, sent, roots.First())
            : sent == 1
                ? Strings.Desktop_FileReceived
                : string.Format(Strings.Desktop_FilesReceived, sent);

    /// <summary>Message d'échec d'un envoi, après combien de fichiers reçus.</summary>
    private static string DescribeUploadFailure(string machine, int sent, string error) => sent switch
    {
        0 => string.Format(Strings.Desktop_UploadFailed, machine, error),
        1 => string.Format(Strings.Desktop_UploadFailedAfter_One, machine, sent, error),
        _ => string.Format(Strings.Desktop_UploadFailedAfter_Other, machine, sent, error),
    };

    private void UpdateDropStatus(TransferProgress? progress)
    {
        if (!_dropRunning || _dropCurrentName is null) return;

        var parts = new List<string> { string.Format(Strings.Desktop_UploadProgress, _dropIndex, _dropTotal), _dropCurrentName };
        if (progress is not null)
        {
            parts.Add(string.Format(Strings.Desktop_Percent, Math.Floor(progress.Fraction * 100)));
            if (FileRow.FormatSpeed(progress.BytesPerSecond) is { Length: > 0 } speed) parts.Add(speed);
        }
        StatusTransfer.Text = string.Join(" · ", parts);
    }
}
