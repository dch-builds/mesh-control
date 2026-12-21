This page gathers every keyboard shortcut in Mesh Control, grouped by where
they work.

![Context menu of a machine: the list shortcuts are shown to the right of the items](images/en/device-menu.png)

Menus show their shortcuts to the right of the items, and button tooltips give
them in parentheses.

## Anywhere

| Shortcut | What it does |
|---|---|
| Ctrl+Alt+W | Open or close [quick search](Quick-search-and-tabs), even from another application. You can change it in [Settings](Settings). |

## Device list

| Shortcut | What it does |
|---|---|
| Ctrl+F | Go to the search box, from anywhere in the window |
| A letter, with the list focused | Start a search with that letter |
| ↓ or Enter, in the search box | Move into the list. If only one machine matches, Enter opens its remote desktop. |
| Esc, in the search box | Clear the search |
| Enter | Open remote desktop on the selected machine |
| Double-click | Open remote desktop on the machine |
| Ctrl+T | Open the terminal of the selected machine |
| Ctrl+E | Open the files of the selected machine |
| F2 | Rename the selected machine |
| Ctrl+Shift+W | Open the MeshCentral web page of the selected machine |
| Ctrl+click, Shift+click | Add to the selection, select a range |
| Ctrl+A | Select all |
| Enter, Ctrl+T, Ctrl+E, with several machines selected | Open remote desktop, terminal or files on every selected machine |
| Esc, with several machines selected | Clear the selection |
| Enter or ↓, in **Filter folders** | Open the first folder found |
| Esc, in **Filter folders** | Clear the folder filter |
| Esc, with settings open | Close the settings pane |

Ctrl+T and Ctrl+E work when the list has the focus. See
[Device list](Device-list).

## Quick search

| Shortcut | What it does |
|---|---|
| ↑ ↓ | Move between results |
| Enter or double-click | Open remote desktop on the machine; among actions, run the action |
| Tab, or → at the end of the text | Show the machine's actions |
| Ctrl+Shift+W | Open the MeshCentral web page of the highlighted machine |
| ← at the start of the text | Go back from the actions to the machines |
| Esc | Go back from the actions to the machines, otherwise close the palette |

## Sessions in tabs

These shortcuts are only caught when two or more sessions are open. With a
single session, they go to the remote machine.

| Shortcut | What it does |
|---|---|
| Ctrl+Tab | Next tab |
| Ctrl+Shift+Tab | Previous tab |
| Ctrl+1 to Ctrl+8 | Tab at that position |
| Ctrl+9 | Last tab |
| Ctrl+F4 | Close the tab on display, or all selected tabs |
| Middle-click a tab | Close that tab, or all selected tabs |
| Shift+click a tab | Select the tabs from the one on display to this one |
| Ctrl+click a tab | Add the tab to the selection, or remove it |
| Ctrl+Shift+G | Switch to grid view, or back to tabs |
| Mouse wheel over the tabs | Scroll the tab strip when the tabs overflow |

## Remote desktop

The shortcuts below stay on your computer: they are not sent to the remote
machine. Every other key is sent to it, except the Windows key.

| Shortcut | What it does |
|---|---|
| Ctrl+Shift+V | Paste the local clipboard on the remote machine |
| Ctrl+Shift+Alt+V | Paste by simulating typing, where Ctrl+V is ignored |
| Ctrl+Shift+C | Get the clipboard of the remote machine |
| Ctrl+Shift+S | Take a screenshot of the remote screen |
| Ctrl+Shift+R | Request a full image again |
| Ctrl+Shift+A | Fit the image to the window, or stop fitting it |
| Ctrl+Shift+F | Enter or exit full screen |
| Ctrl+Shift+Z | Magnifier: draw a rectangle to zoom into; the same shortcut goes back to the whole view |
| Esc, while drawing the magnifier rectangle | Cancel the rectangle |
| Ctrl+Shift+O | View only: watch without sending mouse or keyboard input |
| Ctrl+Shift+D | Unstick the remote keyboard: releases Ctrl, Alt, Shift and Win |
| Ctrl+Shift+Del | Send Ctrl+Alt+Del |
| Ctrl+Shift+← / Ctrl+Shift+→ | Previous or next display, on a machine with several displays |
| Ctrl+Shift+B | Restart the machine, after confirmation |
| Ctrl+Shift+T | Open the machine's terminal |
| Ctrl+Shift+E | Open the machine's files |
| Ctrl+Shift+P | Open the machine's processes |
| Ctrl+Shift+W | Open the machine's MeshCentral web page |

The Windows key is not sent: use the **Shortcuts** menu in the toolbar instead.
See [Remote desktop](Remote-desktop).

## Terminal

These shortcuts apply to both the agent terminal and the SSH terminal, unless
noted otherwise.

| Shortcut | What it does |
|---|---|
| Ctrl+C | Copy the selection; with no selection, interrupt the command |
| Ctrl+Shift+C | Copy the selection, or the whole terminal if nothing is selected |
| Ctrl+Shift+V or middle-click | Paste the clipboard |
| Ctrl+Shift+R | Search the scrollback |
| Enter / Shift+Enter, in the search box | Next / previous match |
| Esc, in the search box | Close the search |
| Ctrl+Shift+K | Open the **Commands** menu (agent terminal only) |
| Ctrl+Shift+D | Show or hide remote desktop as a thumbnail |
| Ctrl+Shift+F | Enter or exit full screen |
| Shift+Page Up / Shift+Page Down | Scroll the scrollback up or down by one page |
| Ctrl+Shift+Home / Ctrl+Shift+End | Jump to the top or bottom of the scrollback |
| Mouse wheel | Scroll the scrollback |
| Ctrl+wheel, Ctrl+Shift+Plus / Ctrl+Shift+Minus | Make the text larger or smaller |
| Ctrl+Shift+0 | Restore the default text size |
| Double-click / triple-click | Select a word / a line |
| Enter, session closed | Reopen the session (agent terminal only) |

Any keystroke brings the view back to the bottom of the scrollback. See
[Terminal and SSH](Terminal-and-SSH).

## Files

| Shortcut | What it does |
|---|---|
| Enter or double-click | Open the folder; on a file on the machine, download it |
| Backspace | Parent folder |
| Del | Delete the selection on the machine, after confirmation |
| Ctrl+X | Cut the selection on the machine |
| Ctrl+C | Copy the selection on the machine |
| Ctrl+V | Paste into the folder shown on the machine |
| F5 | Refresh |

In the pane for this computer, Enter opens a file with its application, and
Del, Ctrl+X, Ctrl+C and Ctrl+V do nothing. See
[Files and transfers](Files-and-transfers).

## Processes

| Shortcut | What it does |
|---|---|
| Ctrl+F | Go to the filter box |
| ↓, in the filter box | Move into the list |
| Esc, in the filter box | Clear the filter |
| Del | End the selected processes, after confirmation |
| F5 | Refresh |

See [Machine tools](Machine-tools).

## On macOS

The macOS version keeps these shortcuts, with a few equivalents:

- quick search: ⌃⌥W by default;
- device list: ⌘F, ⌘T and ⌘E replace Ctrl+F, Ctrl+T and Ctrl+E;
- remote desktop and tabs: the Control key still applies, for example ⌃⇧V to
  paste, ⌃Tab to switch tabs or ⌃⇧G for the grid view; to select tabs, ⇧click
  takes a range and ⌘click adds or removes a tab;
- terminal: ⌘C copies, ⌘V pastes, ⌘F searches, ⌘K clears the screen, ⌃⌘F
  toggles full screen, ⌘+, ⌘− and ⌘0 set the text size. ⌃C always interrupts
  the command;
- files: ⌘X, ⌘C and ⌘V cut, copy and paste on the machine.

## See also

- [Device list](Device-list)
- [Quick search and tabs](Quick-search-and-tabs)
- [Remote desktop](Remote-desktop)
- [Terminal and SSH](Terminal-and-SSH)
- [Files and transfers](Files-and-transfers)
