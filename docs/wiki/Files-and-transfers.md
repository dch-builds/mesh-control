The **Files** window browses a machine's folders and transfers files both
ways, to one machine or several at once.

![Files on the SRV-FILES server, D:\Shares\Common folder](images/en/files.png)

## Open the window

The machine must be online. You can:

- right-click the machine, then click **Files**;
- select it in the list and press Ctrl+E;
- click the files button that appears when you hover over the row;
- from [remote desktop](Remote-desktop), open **⋯** > **Files**, or press
  Ctrl+Shift+E.

The window opens in a tab or in its own window, like other sessions.

## Browse

The header shows the machine name and a status badge: **Connecting…**,
**Connected**, then the number of items in the folder, for example
**2 items**.

- The breadcrumb makes each folder of the path clickable. On Windows, it
  starts at **This PC**, which lists the drives. On Linux and macOS, it starts
  at `/`.
- To open a folder, double-click it, or select it and press Enter.
  Double-clicking a file downloads it.
- To go up one level, click the up arrow or press Backspace.
- To read the folder again, click the refresh button or press F5.
- To select several items, use Ctrl+click or Shift+click.

The columns are **Name**, **Size**, **Modified** and **Type**. An empty folder
shows **This folder is empty**. A folder that cannot be read shows **This
folder could not be read**: insufficient permissions, or the path no longer
exists.

## Upload files to the machine

1. Open the destination folder. On Windows, open a drive first: nothing can be
   placed in **This PC**.
2. Click **Upload** and choose one or more files. You can also drag files or
   folders from File Explorer anywhere onto the window: the message **Drop to
   upload** appears.
3. Follow the progress in the transfer panel, at the bottom of the window.

The folder shown is read again when the uploads finish. A file with the same
name already on the machine is replaced. There is no size limit: the file is
read as it is uploaded.

## Download from the machine

1. Select one or more files or folders.
2. Click **Download**. You can also right-click, then click **Download…**, or
   double-click a file.
3. For a single file, choose its name and location. For several items or a
   folder, choose the destination folder. In dual pane, everything goes
   straight to the folder shown on the left, with no question asked.

A file already on your computer is not overwritten: the copy gets a number,
for example `Staff directory (2).pdf`. A whole drive cannot be downloaded:
open it and select the folders you want.

## Whole folders

Folders are uploaded and downloaded with their whole structure.

- On upload, subfolders are created one by one on the machine. Hidden files
  are sent. System files and symbolic links are skipped.
- On download, the structure is recreated on your computer. Above 10,000
  files, the download is refused: choose more specific folders.
- Only files are transferred: an empty folder is not recreated.

## Transfer queue

Transfers run one after the other in a queue: you can add more without
waiting for the first ones to finish. The transfer panel opens at the bottom
of the window.

- The header shows progress, for example **Uploading · 2 of 5**, then the
  amount transferred, the speed and the time left.
- **Cancel all** stops the current transfer and the ones waiting.
- **Hide details** and **Show details** collapse or expand the list.
- Each file has its own row. An arrow on its icon shows the direction of the
  transfer. Hover over the row to see the source and the destination.
- The button on the right of the row cancels this transfer while it is waiting
  or running. After a failure or a cancel, it becomes **Retry**. On a
  downloaded file, it becomes **Show in File Explorer**.
- **Clear list** removes finished transfers, once the queue is empty.

A failure does not stop the queue: the next file starts, and the failed row
keeps the reason. At the end, the header sums up, for example "4 files
transferred, 1 failed".

Paths are set when files are queued: you can move to another folder during
transfers.

> Closing the window stops the transfers in progress.

## Dual pane

Dual pane shows your computer on the left and the machine on the right.

![Dual pane: this computer on the left, SRV-FILES on the right, two files uploaded](images/en/files-dual-pane.png)

1. **Dual pane**: turns the two panes on or off. Your choice is kept for the
   next windows.
2. The **This computer** pane: your computer's folders, without hidden files.
   It opens on your Downloads folder, then on the last folder shown. Its
   breadcrumb starts at **This PC**. A double-click opens a folder, or opens a
   file with its app. Right-click: **Upload to the machine**, **Open**, **Show
   in File Explorer**.
3. The right arrow uploads the selection from your computer to the folder
   shown on the machine.
4. The left arrow downloads the selection from the machine to the folder shown
   on your computer.
5. The machine pane, here SRV-FILES.
6. The transfer panel, here with the two uploaded files.

You can also drag items from one pane to the other. Over your computer's pane,
the machine's files show the message **Drop to download**.

## New folder, rename, copy, delete

![Context menu of the Accounting folder on SRV-FILES](images/en/files-menu.png)

Right-clicking a folder offers **Open**, **Download…**, **Cut**, **Copy**,
**Paste**, **Rename…**, **Delete…** and **Copy path**.

- To create a folder, click **New folder**, type its name, then click
  **Create**. It is created in the folder shown.
- To rename an item, right-click it, then click **Rename…**. Type the new name
  and click **Rename**.
- To delete, select one or more items, then right-click > **Delete…**, or
  press Delete. Confirm. Mesh Control warns that this cannot be undone, and
  that a folder is deleted with all its contents.
- To copy the full path of an item, right-click it, then click **Copy path**.

The list is read again after each operation.

### Cut, copy and paste on the machine

Files and folders can be copied or moved from one folder of the machine to
another, without going through your computer.

1. Select one or more items, then right-click > **Copy** (Ctrl+C) or **Cut**
   (Ctrl+X). The status bar confirms, for example **2 items copied**.
2. Open the destination folder.
3. Right-click > **Paste** (Ctrl+V). With several items, the menu shows
   **Paste 2 items**.

- **Copy** keeps the originals: you can paste the same copy into several
  folders.
- **Cut** moves the items. After pasting, there is nothing left to paste.
- Folders are copied or moved with all their contents, including from one
  drive to another.
- Pasting a copy into its original folder creates a duplicate:
  `Budget - Copy.xlsx`, then `Budget - Copy (2).xlsx`.
- If items with the same name already exist, Mesh Control asks before
  replacing them: files with the same name are overwritten, and folders with
  the same name merged.
- A folder can't be pasted into itself or into one of its subfolders. Cut
  items can't be pasted back into their own folder.
- If some items could not be pasted, Mesh Control lists them. After a **Cut**,
  only those remain to be pasted.

What you cut or copy stays within the **Files** window: you can't paste from
one machine to another. For that, download the files, then upload them to the
other machine. Drives and the **This PC** root can't be copied.

## Send to multiple devices

The **Send files** window sends the same files to several machines in
parallel.

![Send files window: two files, three devices checked, Windows and Linux destinations](images/en/send-files.png)

### Open the send window

You can:

- in the main window, click **Send files**: the online machines selected in
  the list are already checked;
- right-click a machine, then click **Send files…**;
- right-click a folder in the sidebar, then click **Send files to online
  machines**, followed by the number of machines;
- drag files from File Explorer onto a machine in the list: the window opens
  with these files and this machine;
- in the **Files** window, click **Multiple devices…**: the machine is checked
  and the folder shown becomes the destination;
- in [quick search](Quick-search-and-tabs), choose the **Send files** action.

### Set up the upload

Follow the three numbered steps in the window:

1. **Files**: drag files or folders into the area, or click **Add files…** or
   **Add folder…**. The cross on a row removes it; **Remove all** clears the
   list.
2. **Devices**: check the machines. Only online machines with an agent are
   listed; the others are counted, for example "8 offline devices not listed".
   The search box filters by name, folder or system. A click on the row checks
   or clears the machine. **Select all** checks the machines shown, **None**
   clears them all.
3. **Destination**: one full path per system family, **Windows**
   (`C:\Users\Public\Downloads` by default) and **Linux / macOS** (`/tmp` by
   default). Only the fields needed by the checked machines are shown: in
   the screenshot, both, because SRV-WEB01 runs Linux. **Create the folder if it does not exist** is checked by default. An
   existing file with the same name is replaced.

Then click **Send**, or **Send to 3 devices** if three machines are checked.

### Follow the upload

The window shows overall progress and the progress of each machine. Each
machine has its own connection; four are served at the same time.

- **Cancel all** stops the uploads.
- **Retry**, on a machine's card, or **Retry failed** sends the missed files
  again. Files already received are not sent again.
- **Edit and send again** goes back to the setup, with files and machines
  kept.
- **Close** closes the window. During an upload, Mesh Control asks you to
  confirm first.

When opened from the main window, the window remembers the last destinations
for next time.

## Tips

- To drop a file on a user's desktop, the quickest way is often to drag it
  onto the [remote desktop](Remote-desktop) screen: Mesh Control then offers
  the machine's usual folders.
- On a Mac, the local pane starts at **This Mac**, and the menu offers **Show
  in Finder**.

## See also

- [Device list](Device-list)
- [Remote desktop](Remote-desktop)
- [Terminal and SSH](Terminal-and-SSH)
- [Quick search and tabs](Quick-search-and-tabs)
- [Keyboard shortcuts](Keyboard-shortcuts)
- [Troubleshooting and FAQ](Troubleshooting-and-FAQ)
