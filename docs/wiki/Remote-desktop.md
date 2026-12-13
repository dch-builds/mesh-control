Remote desktop shows a machine's screen and sends your mouse and keyboard
input to it.

![Remote desktop session on ACCT-01, with the toolbar and the status bar](images/en/remote-desktop.png)

## Open a session

To open the desktop of an online machine, you can:

- double-click its row in the list, or select it and press Enter;
- click the desktop button that appears when you hover over the row;
- right-click the machine, then click **Remote desktop**;
- type its name in [quick search](Quick-search-and-tabs), then press Enter.

The session opens in a tab, or in its own window if you cleared **Group
sessions in tabs**. While only one session is open, the toolbar sits in the
title bar.

You set the starting values in [Settings](Settings): **Image quality**,
**Frame rate**, **Image scale**, **Fit the screen to the window** and
**Opening sessions** (**Regular window**, **Windowed full screen
(maximized)** or **Full screen**).

## The toolbar

![Remote desktop toolbar, with numbered items](images/en/remote-desktop-toolbar.png)

1. The machine name and its status dot: green while the session is connected,
   gray during an outage. The reconnection status shows next to it.
2. Image quality: **Troubleshooting**, **Low**, **Balanced**, **High** or
   **Fluid**.
3. Frame rate: from **5 fps** to **40 fps**.
4. Display picker: only appears on a machine with several displays. It shows
   the number of the display you are viewing.
5. **Fit**: the image follows the window size (Ctrl+Shift+A).
6. **Refresh**: requests a full image again (Ctrl+Shift+R). In troubleshooting
   mode, this button becomes **Sharp image**.
7. **Shortcuts**: key combinations sent to the machine.
8. **Paste**: pastes your computer's clipboard on the machine
   (Ctrl+Shift+V).
9. **Type**: pastes by simulating typing (Ctrl+Shift+Alt+V).
10. Clipboard sync: a toggle, blue while it is on.
11. **Copy from**: gets the machine's clipboard (Ctrl+Shift+C).
12. Screenshot (Ctrl+Shift+S).
13. Magnifier: zooms into an area of the screen (Ctrl+Shift+Z).
14. View only: watch without sending mouse or keyboard input (Ctrl+Shift+O).
15. Keyboard: unsticks the remote keyboard (Ctrl+Shift+D).
16. Full screen (Ctrl+Shift+F).
17. Power: restart, sleep or shut down the machine.
18. **⋯**: other tools for the machine, and the image scale.

On the right of the toolbar, a message area confirms each action, for example
"Screenshot saved.". Hover over a button to read its tooltip and shortcut.

In a narrow window, the toolbar tightens: **Refresh**, **Paste**, **Type** and
**Copy from** shrink to their icon, the message area disappears, then **Copy
from**, screenshot, magnifier and keyboard unstick move to the **⋯** menu.
Their shortcuts keep working.

Without leaving the session, the **⋯** menu also opens **Terminal**
(Ctrl+Shift+T), **Files** (Ctrl+Shift+E), **Processes…** (Ctrl+Shift+P),
**MeshCentral web page** (Ctrl+Shift+W) and **System information…**.

## Quality, frame rate and scale

![Image quality list open on ACCT-01: Troubleshooting, Low, Balanced, High, Fluid](images/en/remote-desktop-quality.png)

The quality sets how much the image is compressed. Click its list, right after
the machine name in the toolbar, then choose:

| Quality | Use |
|---|---|
| **Troubleshooting** | Very slow link: maximum compression, image reduced to about 1,280 pixels wide, 5 fps at most, a single display |
| **Low** | Slow network: more compressed image |
| **Balanced** | Default setting |
| **High** | Sharper image, more data |
| **Fluid** | Watching video: 40 fps in good quality. Needs a good connection |

The frame rate sets how many images per second you receive: 5, 10, 15, 20,
25, 30 or 40. In **Troubleshooting** and **Fluid** modes, the list is grayed
out: the mode sets the rate itself. Your choice comes back when you leave the
mode.

### Troubleshooting mode and sharp image

In troubleshooting mode, text quickly becomes hard to read. To read it, click
**Sharp image** or press Ctrl+Shift+R: the screen arrives once in good
quality, then maximum compression resumes. Since the machine then only sends
the areas that change, text stays sharp until it changes.

### Image scale

In **⋯** > **Image scale**, choose **100% — actual size**, **75%**, **50% —
half the data** or **33% — slow link**. The machine then encodes fewer pixels:
this is the most effective setting on a slow link. The status bar shows the
size of the image received and the scale, for example `960 × 540 · 50%`.

## Fit to window and magnifier

**Fit** is checked by default: the image fills the window and keeps its
proportions. Clear it to see the screen at actual size, with scroll bars.
Ctrl+Shift+A switches between the two.

To zoom into an area of the screen:

1. Click the magnifier, or press Ctrl+Shift+Z.
2. Draw a rectangle on the remote screen. Esc or a right-click cancels.
3. The area fills the window. You can still use the mouse on the machine.

A badge in the top right corner shows the zoom level, for example
"Zoom ×2.5". Click it, click the magnifier, or press Ctrl+Shift+Z to go back
to the full view. Shift+click the magnifier to draw a new area inside the
zoomed view. The magnifier checks **Fit** if needed.

## Full screen and floating bar

To switch to full screen, click the full screen button or press
Ctrl+Shift+F. The toolbar, the status bar and the tab strip disappear. A
reminder shows for a few seconds. Esc is not used: the key stays available for
the machine.

Move the mouse to the very top of the screen: a floating bar slides down.
On macOS, the system menu bar also slides down there, so the floating bar
appears a little lower, below it: move the mouse down to reach it.

![Full screen floating bar, with numbered items](images/en/remote-desktop-fullscreen.png)

1. The machine name and its status dot.
2. **Paste**.
3. **Type**.
4. Clipboard sync.
5. **Shortcuts**.
6. **Ctrl+Alt+Del**: sends the combination to the machine.
7. View only.
8. Screenshot.
9. **Exit**: leaves full screen.

The bar slides back up when the mouse moves away. You can also press
Ctrl+Shift+F to go back to a window.

## View only

To watch a machine without the risk of a stray click, click the eye or press
Ctrl+Shift+O. The image stays live, but no mouse or keyboard input goes to the
machine. A **View only** badge reminds you of it in the top left corner: click
it to take back control.

In view only, **Paste**, **Type**, **Shortcuts** and **Ctrl+Alt+Del** are
grayed out. Screenshot, magnifier, full screen and file drag and drop stay
available. Your computer's own shortcuts, such as Alt+F4, act on your
computer.

## Clipboard

The clipboard is exchanged as text, in four ways.

### Paste

Click **Paste** or press Ctrl+Shift+V. Mesh Control writes your text to the
machine's clipboard, then sends Ctrl+V to it. This is instant, even for a long
text. If the server refuses this write, or if the machine does not confirm it,
the text is typed instead.

### Type

Click **Type** or press Ctrl+Shift+Alt+V. The text is entered one character at
a time. It is slow, but it works everywhere, even where Ctrl+V is ignored:
sign-in screen, console, some terminals. Accented characters come through,
whatever the remote keyboard layout. Above 2,000 characters, Mesh Control asks
you to confirm. While typing, the button becomes **Stop**.

### Sync

Click the sync button to turn it on: whatever you copy on one side becomes
available on the other, both ways. Your text goes to the machine as soon as you
come back to the session. The machine's clipboard is read every two seconds
while the session is in the foreground. Sync is off by default; your choice is
kept for the next sessions.

### Copy from

Click **Copy from** or press Ctrl+Shift+C: the machine's clipboard is copied
once to your computer's clipboard.

> The clipboard depends on the server: `clipboardget` and `clipboardset` must
> not be disabled there. See [Server requirements](Server-requirements).

## Shortcuts, Ctrl+Alt+Del and the Windows key

Most keys go to the machine as they are. Combinations that your own computer
keeps for itself go through the **Shortcuts** menu.

![Shortcuts menu open on ACCT-01](images/en/remote-desktop-shortcuts.png)

The menu follows the machine's system: one list for Windows (**Ctrl + Alt +
Del**, **Alt + Tab**, **Win**, **Win + D**, **Win + R**, **Win + L**…),
another for Linux (**Ctrl + Alt + T**, TTY consoles…). The **EDITING** section
offers copy, paste, cut, select all, undo, save and **Esc**.

### Ctrl+Alt+Del

Press Ctrl+Shift+Del, or click **Ctrl+Alt+Del** in the full screen floating
bar. This shortcut uses the protocol's dedicated command, the only one that
reaches the Windows security screen. For example, this is what you need to
unlock the SRV-DC01 server.

### Windows key

It is not sent: your own computer catches it. Choose **Win** or **Win + …** in
the **Shortcuts** menu.

### Stuck keyboard

If the machine behaves as if Ctrl, Alt or Shift were held down, click the
keyboard button or press Ctrl+Shift+D.

The side buttons of the mouse act as Back and Forward.

> On a Mac, the Ctrl+Shift+… shortcuts use the Control key. The Command key is
> sent as Ctrl: Cmd+C copies on the remote machine.

## Multiple displays

On a machine with several displays, such as ACCT-01, a display button appears
in the toolbar.

![Display menu open on ACCT-01](images/en/remote-desktop-displays.png)

1. Click the display button.
2. Choose a display (**Display 1 — 1920×1080**, **Display 2 — 1920×1080**…),
   or **All displays** to see them combined in a single image. A check mark
   shows the display you are viewing.

Ctrl+Shift+← and Ctrl+Shift+→ move from one display to the next, **All
displays** included. These shortcuts are only caught on a machine with several
displays.

In troubleshooting mode, **All displays** is replaced by the first display, to
keep the image light. The view comes back when you leave the mode.

## Screenshot

To save the remote screen as a PNG, click the screenshot button or press
Ctrl+Shift+S.

- On Windows, the **Save screenshot** dialog suggests a name made of the
  machine, the date and the time, for example
  `ACCT-01_2026-11-28_104215.png`. The image is also copied to the clipboard,
  ready to paste into a ticket.
- On a Mac, the screenshot is saved directly to the Pictures folder.

The screenshot uses the image already received. At a reduced scale, it is
therefore smaller than the actual screen.

## Upload files by drag and drop

To drop files on the machine without opening the
[Files](Files-and-transfers) window:

1. Drag files or folders from File Explorer onto the remote screen. The
   message **Drop to upload to the machine** appears.
2. Drop them. The **Where should these files go?** dialog opens.
3. Under **Locations**, choose a folder on the machine: each user's desktop,
   downloads and documents (OneDrive included), **Public desktop**, **Public
   downloads**, drives. On Linux: each user's folders, `/tmp` and `/`.
   Double-click to upload right away.
4. For another folder, click **Browse…**: a click picks a folder, a
   double-click opens it. You can also type a full path in **Destination
   folder**, for example `C:\Users\accounting\Desktop`.
5. Click **Upload**.

The folder is created if it does not exist. A file with the same name is
replaced. Folders keep their structure.

Progress shows in the status bar, with a **Cancel** button. Files dropped
during an upload join the queue. The last folder chosen for a machine is
offered first, under **Last folder used**, until you quit Mesh Control.

## Desktop docked in a terminal

From a [terminal](Terminal-and-SSH), you can keep the machine's screen in
sight while you type commands.

1. In the terminal, click **Desktop**, then **Dock at the bottom right of the
   terminal**. You can also press Ctrl+Shift+D.
2. A thumbnail of the desktop opens at the bottom right of the terminal.

In the thumbnail:

- The keyboard goes where you last clicked: to the terminal by default, to the
  desktop after a click on the image. A blue frame shows that the desktop has
  the keyboard.
- To resize it, drag its top left corner. Its size is remembered.
- To collapse it to its header, double-click the header: the image is then no
  longer received. A click brings it back. From the terminal, Ctrl+Shift+D
  collapses and restores it.
- To make the desktop full size without cutting the connection, choose **Open
  in a tab** (or **Open in a window**), or press Ctrl+Shift+F in the
  thumbnail.
- **Close the remote desktop** closes the thumbnail and its connection.
  Closing the terminal closes it too.

The toolbar and the status bar are hidden in the thumbnail. The Ctrl+Shift+…
shortcuts keep working while the desktop has the keyboard.

## Power

Click the power button, then **Restart…** (Ctrl+Shift+B), **Sleep…** or
**Shut down…**. A confirmation appears: Enter confirms.

After a restart requested from here, the session resumes on its own when the
machine is back, even after long updates. The message "Machine restarted."
tells you so.

A machine that is shut down only comes back with a Wake-on-LAN wake-up or
physical access. See [Device list](Device-list).

## Status bar

The status bar, below the image, updates every second:

- latency, the round trip to the machine, for example **Latency 42 ms**;
- throughput of the image stream, for example **Throughput 178 KB/s**;
- resolution of the image received, for example `1920 × 1080`. At a reduced
  scale, the scale follows: `960 × 540 · 50%`;
- on the right, the data received since the session started, for example
  **972 KB received**;
- during a drag and drop upload: the current file, its progress and the
  **Cancel** button.

### Slow link banner

When latency goes over one second twice in a row, a banner appears at the
bottom of the image: "Slow connection: the image is lagging behind.". Click
**Switch to troubleshooting mode**, or **Dismiss**. The banner only appears
once per session.

## Reconnection

If the connection drops (network, machine restart), the session recovers on
its own. The status dot turns gray and "Reconnecting… (attempt 2/12)" shows
next to the name. Attempts are spaced from 2 to 15 seconds apart: recovery
covers about two minutes.

After 12 failed attempts, the session stays closed and the **Reconnect**
button appears in the toolbar. Click it to connect again.

When you are not looking at the session (tab in the background, window
minimized), the image is no longer received. It comes back in full when you
return.

## Session shortcuts

| Shortcut | Action |
|---|---|
| Ctrl+Shift+V | Paste |
| Ctrl+Shift+Alt+V | Paste by typing |
| Ctrl+Shift+C | Copy from the machine |
| Ctrl+Shift+S | Screenshot |
| Ctrl+Shift+R | Refresh, or sharp image in troubleshooting mode |
| Ctrl+Shift+A | Fit or actual size |
| Ctrl+Shift+Z | Magnifier |
| Ctrl+Shift+O | View only |
| Ctrl+Shift+F | Full screen |
| Ctrl+Shift+D | Unstick the remote keyboard |
| Ctrl+Shift+Del | Send Ctrl+Alt+Del |
| Ctrl+Shift+← / → | Previous or next display |
| Ctrl+Shift+B | Restart the machine |
| Ctrl+Shift+T | Terminal |
| Ctrl+Shift+E | Files |
| Ctrl+Shift+P | Processes |
| Ctrl+Shift+W | MeshCentral web page |

Other Ctrl+Shift+… combinations go to the machine. The full list is on the
[Keyboard shortcuts](Keyboard-shortcuts) page.

## Tips

- On a slow link, first try **⋯** > **Image scale** > **50% — half the
  data**: the image keeps its quality, only its size goes down. Switch to
  **Troubleshooting** if that is not enough.
- To watch a video, choose **Fluid**.
- A locked server shows the "Ctrl+Alt+Del" screen: press Ctrl+Shift+Del.

## See also

- [Device list](Device-list)
- [Terminal and SSH](Terminal-and-SSH)
- [Files and transfers](Files-and-transfers)
- [Machine tools](Machine-tools)
- [Quick search and tabs](Quick-search-and-tabs)
- [Settings](Settings)
- [Troubleshooting and FAQ](Troubleshooting-and-FAQ)
