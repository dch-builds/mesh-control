Quick search opens a machine in a few keystrokes, from any application. Tabs
then group your sessions in a single window.

## Quick search

![Quick search palette: search box (1), recent connections at the top of the list (2), help line at the bottom (3)](images/en/quick-search.png)

### Open the palette

- Press Ctrl+Alt+W, wherever you are. Mesh Control can be in the background or
  minimized to the notification area. The shortcut is shown at the top of the
  main window, next to the server name.
- You can also right-click the Mesh Control icon in the notification area,
  then choose **Quick search…**.
- The same shortcut closes the palette. It also closes as soon as you click
  elsewhere.
- If Mesh Control is not connected to the server, the shortcut shows the main
  window instead.

### Open a machine

1. Type part of the machine's name, or of its folder, in the
   **Machine name…** box (1). Search ignores accents and case.
2. Pick the machine in the list (2) with ↑ and ↓. With nothing typed, the list
   starts with your recent connections, marked **🕘 Recent**, followed by the
   other machines, online ones first. As you type, names that start with your
   text come first.
3. Press Enter, or double-click: the machine's remote desktop opens.

The help line (3) reminds you of the useful keys. Each machine shows its folder
and its status, **Online** or **Offline**. The palette shows at most 50
machines: beyond that, refine your search.

To open the MeshCentral web page of the highlighted machine directly, press
Ctrl+Shift+W.

### Choose another action

![Actions for ACCT-04, offline: selected machine (1), unavailable actions grayed out (2)](images/en/quick-search-actions.png)

1. Highlight the machine, then press Tab. The → key does the same when the
   cursor is at the end of the text.
2. The banner at the top (1) shows the selected machine, for example
   "ACCT-04 · choose an action". The list (2) offers
   the same actions as right-clicking in the [device list](Device-list):
   **Remote desktop**, **Terminal**, **Files**, **Send files**,
   **SSH terminal**, **Open web page**, **System information**,
   **Processes**, **Open a URL**, **Wake up**, **Restart**, **Sleep**,
   **Shut down**, **Add to favorites** (or **Remove from favorites**),
   **Share a link**, **Rename** and **Copy name**.
3. Type in the **Search for an action…** box to filter the actions, then press
   Enter to run the highlighted one.
4. To go back to the machines, press Esc, or ← when the cursor is at the start
   of the text.

- The filter also understands keywords: "rdp" or "screen" find
  **Remote desktop**, "wol" finds **Wake up**, "kill" finds **Processes**.
- An action that can't run stays in the list, grayed out, with the reason:
  **Machine offline** or **No agent installed**. It does nothing.
- Restart, sleep and shut down ask for confirmation, just as they do from the
  list.
- The action runs without showing the main window, so you stay in what you
  were doing.

### Change the shortcut

1. Open [Settings](Settings) (the ⚙ button at the top right of the main
   window).
2. In the **Quick search** section, click the **Keyboard shortcut** box.
3. Press the combination you want. It must include at least one modifier:
   Ctrl, Alt, Shift or Win.
4. Click **Save**. The new shortcut works right away.

- To turn the shortcut off, clear **Enable the global shortcut**.
- If another application already uses the combination, the header of the main
  window says so, for example "shortcut Ctrl+Alt+W unavailable (already in
  use)". Pick another one.

## Sessions in tabs

![Sessions window: tab strip (1) with the ACCT-01 desktop, the SRV-WEB01 terminal and the SRV-FILES files, close button of the active tab (2)](images/en/sessions-tabs.png)

By default, each remote desktop, terminal, SSH terminal or file browser opens in
a tab of the same window. The window title shows the name of the machine on
display.

- As long as only one session is open, there are no tabs: the session's
  toolbar takes over the title bar.
- From the second session on, the tab strip (1) moves into the title bar. Each
  tab shows an icon (🖥 desktop, ▶ terminal, 📁 files) and the machine name.
- To close a tab, click its cross (2), middle-click it, or press Ctrl+F4.
  Right-clicking a tab also offers **Close tab** and **Close other tabs**.
- When the tabs overflow, arrows appear at both ends of the strip. The mouse
  wheel over the tabs scrolls them too. The active tab always stays visible.
- A remote desktop moved to the background stops receiving images. It resumes
  with a full image when you come back to its tab.
- Closing the last tab closes the window. Closing the window closes all of its
  sessions.

### Select and close several tabs

![Shift+click on ACCT-03: tabs ACCT-01 to ACCT-03 are selected (1), ACCT-05 is not](images/en/sessions-tabs-selected.png)

1. Shift+click a tab: every tab between the one on display and this one is
   selected (1). Ctrl+click adds a tab to the selection, or removes it.
2. Click the cross of any of them: all the selected tabs close at once. A
   middle click and Ctrl+F4 do the same.

- Selected tabs get the same background as the active tab. The session on
  display does not change.
- The cross's tooltip says what it closes, for example
  "Close the 3 selected tabs".
- Right-clicking a selected tab offers **Close the 3 selected tabs** and
  **Close other tabs**, which keeps the selection and closes the rest.
- A plain click on a tab clears the selection.

### Grid view of remote desktops

![Grid of four remote desktops, ACCT-01, 02, 03 and 05, opened with the button left of the tabs (1)](images/en/sessions-grid.png)

To watch several machines at once, the grid view shows every open remote
desktop side by side.

1. Open at least two remote desktops, for example all at once from the
   [selection](Device-list#open-several-sessions-at-once).
2. Click the grid button (1), left of the tabs, or press Ctrl+Shift+G. The
   window title becomes "Grid of 4 desktops".
3. To go back to tabs, click the button again, press Ctrl+Shift+G or click a
   tab.

Each tile has a header: status dot, machine name, connection state, then three
buttons, described by their tooltips:

- the keyboard, "Take control of this desktop without leaving the grid": the
  tile gets the keyboard and mouse, and is framed in color. Another click
  gives control back. Only one tile at a time has control;
- the arrows, "Enlarge in its tab (double-click)": the desktop comes back full
  size in its tab. Double-clicking the tile does the same;
- the cross: closes the remote desktop of that machine.

When the connection is lost, one more button, "Reopen the remote desktop
session", appears in the header.

- By default, tiles are view-only: a click on a desktop is not sent to the
  machine. Nothing can be clicked on the wrong computer by mistake.
- The layout adapts to the number of desktops, from 2 side by side to a 3 × 3
  grid or more, to give each one the largest possible image.
- To spare the network, each machine sends in the grid an image scaled down
  to its tile, at a lighter quality and 5 frames per second at most. It goes
  back to the chosen quality as soon as its desktop returns to a tab.
- A desktop opened while the grid is shown takes its place in it.
- Only remote desktops go into the grid. Terminals and file browsers stay in
  their tabs.
- The grid closes by itself when fewer than two desktops remain.

### Tab shortcuts

| Shortcut | What it does |
|---|---|
| Ctrl+Tab | Next tab |
| Ctrl+Shift+Tab | Previous tab |
| Ctrl+1 to Ctrl+8 | Tab at that position |
| Ctrl+9 | Last tab |
| Ctrl+F4 | Close the tab on display, or all selected tabs |
| Shift+click, Ctrl+click on a tab | Select a range of tabs, add or remove a tab |
| Ctrl+Shift+G | Switch to grid view, or back to tabs |

These shortcuts are only caught when two or more sessions are open. With a
single session, they go to the remote machine, where they keep their meaning
(Ctrl+Tab in a browser, Ctrl+F4 to close a document).

### One window per session

To open each session in its own window:

1. Open [Settings](Settings).
2. In the **Remote desktop** section, clear **Group sessions in tabs**.
3. Click **Save**.

The setting applies to sessions opened afterwards. Tool windows (processes,
system information, sharing, sending files) always open on their own.

## Tips

- The palette covers most needs: Ctrl+Alt+W, three letters, Enter, and remote
  desktop is open.
- To keep the palette one keystroke away when you close the main window, leave
  **Keep the application in the notification area** checked in
  [Settings](Settings).

## See also

- [Device list](Device-list)
- [Remote desktop](Remote-desktop)
- [Keyboard shortcuts](Keyboard-shortcuts)
- [Settings](Settings)
