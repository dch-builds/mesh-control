The main window shows every machine on your MeshCentral server, with its status
in real time. This is where you open a session or run an action on a machine.

![Device list in columns: Favorites and Recent sections at the top, then the Accounting and Front desk folders](images/en/device-list.png)

## The two layouts

The button to the right of the sort button, in the toolbar, switches between the
two layouts. Its tooltip reads **Show the sidebar** or
**Hide the sidebar (column list)**. Your choice is remembered.

**Column list** (sidebar hidden, the original layout)
- One row per machine, with the **Name**, **System**, **IP address**, **User**
  and **Last seen** columns.
- Machines are grouped by MeshCentral folder, below the **★  Favorites** and
  **🕘  Recent** sections.

**Folder sidebar**
- On the left, the views (**All machines**, **Favorites**, **Recent**,
  **In session**), then the **Folders**.
- On the right, the title of the view with its counter, and the machines as
  cards: name, system and IP address.

![Sidebar layout: views, folders and counters, machines as cards](images/en/device-list-folders.png)

To collapse a folder, click its header. The chevron button at the far right of
the toolbar collapses or expands every folder shown (**Collapse all folders**,
**Expand all folders**). It only appears when several folders are shown.
Collapsed folders are remembered between launches.

The **Refresh** button, at the top right, reloads the list from the server.

## Machine status

A single dot sums up the status of each machine:

| Dot | Status |
|---|---|
| Solid green | Online |
| Solid blue | Online, a MeshCentral user is connected (**In session**) |
| Empty circle | Offline |
| Dotted circle | Inactive: offline for more than 30 days |
| Bell | Offline, you will be notified when it is back (see below) |

- Hover over the dot to read the status and when the machine was last seen.
- The **Last seen** column shows when the machine was last seen: "online",
  "2 h", "1 mo"… It turns orange after 30 days and fades after six months. On
  cards, it appears next to the dot of offline machines.
- The name of an offline machine is grayed out.
- The **User** column shows the MeshCentral user connected to the machine, with
  their initials in a badge: blue for your own sessions ("you"), orange for a
  colleague. In the screenshot, `jordan.lee` is in session on `ACCT-01`. The
  badge tooltip lists each user and their session type.

## Search

![Search for "srv": the search box (1) and the servers found](images/en/device-list-search.png)

1. Click the **Search by name, IP address, system or user** box (1), or press
   Ctrl+F from anywhere in the window. You can also just type while the list
   has the focus: your typing goes into the box.
2. Type part of the name, folder, system, IP address or connected user. Search
   ignores accents and case. Matching text is highlighted.
3. Press ↓ or Enter to move into the list. If only one machine matches, Enter
   opens its remote desktop right away.
4. Press Esc to clear the search.

With the sidebar, search covers the whole fleet, whatever folder is selected,
and the title becomes "Search “srv”". It also covers hidden folders.

## Filter with chips

Below the search box, each chip filters the list and shows its counter. They
come in three groups:

- status: **Online**, **Offline**, **In session**;
- selection: **Favorites**, **Recent**;
- system: **Windows**, **Linux**, **macOS**.

![Filter chips with their counters, the Linux chip (1) turned on](images/en/device-list-filter.png)

- Only one chip per group is active. Groups add up: **Windows** and
  **Online** give the Windows machines that are online.
- Click an active chip to turn it off. **All** removes every filter.
- Each counter tells how many machines would remain if you turned the chip on,
  given the search, the selected folder and the other chips.
- A chip that matches no machine at all disappears. A chip that the other
  filters bring down to zero stays, dimmed.
- With the sidebar, **Favorites** and **Recent** become views in the pane:
  their chips are no longer shown.

The toolbar counter sums it all up: "24 devices · 16 online", or "5 of 24
shown · 16 online" while filtering. When no machine matches, the list tells you
why and offers **Clear search and filters**.

## Sort

The sort button shows the current sort (**Name** by default). Click it to
choose:

- **Name**;
- **Online first**;
- **Last seen**: online machines first, then the others, from the most recently
  seen to the oldest;
- **System**: by family, then by version.

Sorting applies within each folder and is remembered. In the column list, you
can also click the **Name**, **System** or **Last seen** header to sort by that
column. An arrow marks the sort column.

## Favorites and recent machines

To pin a machine, click the ☆ star at the end of its row. A filled ★ star marks
a favorite; click it again to remove it. The context menu
(**Add to favorites**), the selection bar and
[quick search](Quick-search-and-tabs) do the same.

Mesh Control also remembers the last ten machines you opened in remote desktop,
terminal, SSH terminal or files.

- In the column list, the **★  Favorites** and **🕘  Recent** sections come
  first. A machine appears there in addition to its row in its folder.
  **🕘  Recent** follows the order of use and leaves out favorites, already
  listed above. Both sections disappear while you search or filter.
- With the sidebar, **Favorites** and **Recent** are views in the pane.
- The **Favorites** and **Recent** chips show the same machines, without
  grouping them by folder.

Favorites and recent machines are saved in your settings, on this computer.

## Sidebar folders

The left pane holds the views and folders:

- **All machines**: the whole fleet, grouped by folder;
- **Favorites** and **Recent**: shown as soon as they hold a machine;
- **In session**: online machines where a MeshCentral user is connected;
- **Folders**: the MeshCentral device groups. Pinned folders come first, then
  the others in alphabetical order.

**Counters.** Each entry has an "online / total" counter, for example 4 / 5 for
**Accounting**. While chips are active, it counts in blue the machines that
match the filters. An entry whose counter drops to zero is dimmed.

**Filter folders.** The **Filter folders** box, at the top of the pane, narrows
the folder list. Enter or ↓ opens the first folder found; Esc clears the
filter.

**Width.** To widen the pane, drag its right edge. The width is remembered.

**Folder menu.** Right-click a folder (1):

![Menu of the Remote workers folder (1): actions on its machines, pin, hide](images/en/device-list-folder-menu.png)

- **Open remote desktops of online machines (2)**: one tab per machine, as
  with [opening several sessions at once](#open-several-sessions-at-once);
- **Wake up offline machines (3)**: sends a Wake-on-LAN signal to all of its
  offline machines;
- **Send files to online machines (2)**: opens the send files window with
  these machines already checked;
- **Notify me when offline machines are back (3)**, or
  **Stop notifying me when they are back (3)** if the alert is already set;
- **Pin to the top of the pane**, or **Unpin**;
- **Hide this folder**.

The number in parentheses tells how many machines are concerned: in the
screenshot, the **Remote workers** folder has two machines online and three
offline.

The machine actions are also offered on the **Favorites**, **Recent** and
**In session** views. They are not offered on **All machines**, so that you
don't act on the whole fleet by mistake.

**Hidden folders.** A hidden folder disappears from the pane and from the list,
in both layouts. It stays available under the "1 hidden folder" entry, at the
bottom of the pane, and search still covers it. To show it again, right-click
that entry, then choose **Show “Workshop” again** or **Show all again**.

## Multiple selection and bulk actions

![Three machines of the Accounting folder selected, and the selection bar (1)](images/en/device-list-selection.png)

1. Select several machines: Ctrl+click, Shift+click, or Ctrl+A to select them
   all.
2. As soon as two machines are selected, the selection bar (1) appears below
   the list. It shows how many machines are selected and how many are online.
3. Click an action: **Open**, **Wake up**, **Restart…**, **Shut down…**,
   **Add to favorites** or **Send files**.

- A button is enabled only if at least one machine qualifies. **Wake up**
  targets offline machines; **Restart…**, **Shut down…** and **Send files**,
  online machines with an agent.
- **Restart…** and **Shut down…** ask for a confirmation that lists the
  machines. Machines that are offline or have no agent are skipped, and the
  confirmation says so.
- **Add to favorites** becomes **Remove from favorites** when all selected
  machines are already favorites.
- Right-clicking the selection offers only the bulk actions, including
  **Sleep…**, **Notify me when they are back (1)** and **Copy names (3)**.
- To clear the selection, press Esc or click the cross at the end of the bar.

### Open several sessions at once

![Five Accounting computers selected: Open button of the selection bar (1) and its menu, Open remote desktops on 4 machines (2)](images/en/device-list-open-many.png)

1. Select the machines, for example a whole folder with a Shift+click.
2. Click **Open** (1), at the start of the selection bar.
3. Choose **Open remote desktops on 4 machines** (2),
   **Open terminals on 4 machines** or **Open files on 4 machines**.

Each machine opens in its own tab. The first one comes to the front, the
others are added behind it. To see them all at once, switch to the
[grid view](Quick-search-and-tabs#grid-view-of-remote-desktops).

- Enter, Ctrl+T and Ctrl+E do the same on a selection, and so does
  right-clicking the selection.
- Machines that are offline or have no agent are skipped, and a notification
  says so. In the screenshot, ACCT-04, offline, is left out: four desktops
  open for five selected machines.
- A session that is already open is not opened twice: its tab is simply
  reused.
- Connections start one after the other, a third of a second apart, so as not
  to overload the server.
- Beyond eight sessions, Mesh Control asks for confirmation and lists the
  machines.
- If each session opens in its own window (**Group sessions in tabs**
  cleared), the windows are cascaded.

## Notify me when it is back

When a machine is offline, Mesh Control can notify you as soon as it
reconnects.

![Context menu of ACCT-04, offline: Notify me when it is back (1)](images/en/device-menu-offline.png)

1. Right-click the offline machine, then choose **Notify me when it is back**
   (1). You can also click the bell among the quick actions, or use the menu of
   a folder or of a selection.
2. The status dot of the machine turns into a bell.
3. When the machine is back, a Windows notification appears:
   **“ACCT-04” is online**. Click it to open remote desktop.

- The alert works only once: it clears itself when the machine is back. To
  cancel it before then, choose **Stop notifying me when it is back**.
- If several machines come back at the same time, a single notification lists
  them all.
- Alerts last as long as Mesh Control is running: they are lost if you quit
  the application. With **Keep the application in the notification area**
  (on by default, see [Settings](Settings)), closing the window does not quit
  the application.

## Context menu

Right-click a machine to see all of its actions. Keyboard shortcuts are shown
on the right.

![Context menu of ACCT-01, an online favorite machine](images/en/device-menu.png)

| Item | What it does |
|---|---|
| **Remote desktop** (Enter) | Opens [remote desktop](Remote-desktop). Double-clicking the row does the same. |
| **Terminal** (Ctrl+T) | Command prompt or PowerShell through the agent. See [Terminal and SSH](Terminal-and-SSH). |
| **Files** (Ctrl+E) | Browse and transfer files. See [Files and transfers](Files-and-transfers). |
| **Send files…** | To this machine and others, in parallel. |
| **SSH terminal** | Requires SSH to be enabled on the MeshCentral server. |
| **Wake up (Wake-on-LAN)** | Sends a wake-up signal. |
| **Notify me when it is back** | Offline machines only (see above). |
| **Restart…**, **Sleep…**, **Shut down…** | After confirmation. |
| **Processes…** | View and end processes. See [Machine tools](Machine-tools). |
| **Open a URL…** | Opens the machine's browser at an address. |
| **Add to favorites** / **Remove from favorites** | Pins or unpins the machine. |
| **Share a link…** | Creates a temporary public link. |
| **Rename…** (F2) | See below. |
| **Copy name** | Copies the machine's name. |
| **System information…** | Processor, memory, disks, BIOS. |
| **Open the web page…** (Ctrl+Shift+W) | Opens the machine's page in MeshCentral, in your browser. |

Items that go through the agent (desktop, terminal, files, send files, power,
processes, URL) are grayed out when the machine is offline or has no agent.
**SSH terminal**, which goes through the server, is grayed out only for an
offline machine. Wake-up, the back-online alert, favorites, sharing, renaming,
copying the name, system information and the web page remain available for an
offline machine.

## Quick actions on hover

When you hover over a row, icon buttons appear on the right, just before the
star. Their tooltip tells what they do:

- online machine: **Remote desktop**, **Terminal** and **Files**;
- offline machine: **Wake up (Wake-on-LAN)** and a bell,
  **Notify me when it is back online**.

![The FRONTDESK-01 row under the mouse, outlined: three icons on the right for remote desktop, terminal and files](images/en/device-list-hover.png)

- Clicking one of these buttons also selects the row.
- The star, always visible, pins the machine to or removes it from favorites.
- To send files to an online machine, drag them from File Explorer onto its
  row: the send files window opens, ready to go.

## Rename a machine

1. Select the machine, then press F2. You can also right-click it, then choose
   **Rename…**.
2. In the **Rename device** box, type the new name.
3. Click **Rename**.

- The name changes in MeshCentral, for every user of the server. The machine's
  network name does not change.
- You can rename an offline machine too.
- The name can be up to 256 characters long.

## Tips

- Enter opens remote desktop on the selected machine, Ctrl+T its terminal,
  Ctrl+E its files. On a selection, they open those of every selected machine.
  The full list is in [Keyboard shortcuts](Keyboard-shortcuts).
- To fit more machines on screen, choose **Compact** under **List density**, in
  the **Appearance** section of [Settings](Settings).
- To open a machine without going through this window, use
  [quick search](Quick-search-and-tabs).

## See also

- [Remote desktop](Remote-desktop)
- [Terminal and SSH](Terminal-and-SSH)
- [Files and transfers](Files-and-transfers)
- [Machine tools](Machine-tools)
- [Quick search and tabs](Quick-search-and-tabs)
- [Keyboard shortcuts](Keyboard-shortcuts)
