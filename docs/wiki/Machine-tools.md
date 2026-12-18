A machine's menu gathers its administration tools: processes, system
information, share links, opening a URL, the MeshCentral web page, power
actions, and back-online alerts.

![Context menu of ACCT-01: SSH terminal, Processes…, Share a link…, System information…](images/en/device-menu.png)

To open it, right-click the machine in the list. Some entries need the machine
to be online with an agent; the others go through the server and remain
available while it is offline.

| Menu entry | Offline machine |
|---|---|
| **Wake up (Wake-on-LAN)** | yes: that is what it is for |
| **Notify me when it is back** | only shown when offline |
| **Restart…**, **Sleep…**, **Shut down…** | no |
| **Processes…**, **Open a URL…**, **Open a tunnel…** | no |
| **Share a link…** | yes |
| **System information…** | yes, partly |
| **Open the web page…** | yes |

**Open a tunnel…** has its own page: [Port tunnels](Port-tunnels).

## Processes

The processes window lists the programs running on the machine and lets you
end them.

![Processes window for ACCT-02, Users chip active, notepad.exe selected](images/en/processes.png)

To open it: right-click the machine, then **Processes…**. From the remote
desktop: Ctrl+Shift+P.

1. The search box: by process name, PID, or user, ignoring accents and case.
   Ctrl+F puts the cursor there, Esc clears it.
2. The chips: **All**, **Users** (the programs you usually end, active in the
   screenshot), or **System** (system and service processes, to end with
   care). Their counts follow the search, and the title shows how many
   processes are listed, for example "9 of 25 processes shown".
3. **Auto**: reloads the list every 5 seconds.
4. **Refresh**: reloads the list now (F5).
5. **End**: ends the selected processes (Del).

System and service processes are shown in gray, with a gear icon. Click the
**Name**, **PID**, or **User** header to sort that column; click again to
reverse the order.

### Ending a process

1. Select one or more processes (Ctrl+click, Shift+click).
2. Click **End**, press Del, or right-click, then **End**. When you hover over
   a row, it also shows its own **End** button.
3. Confirm. The confirmation lists the processes and warns you if the
   selection includes system processes.

Every end is checked. Mesh Control first asks for a normal end. If the process
is still running a second and a half later, it is **force-ended**
(`taskkill /F` on Windows, `kill -9` on Linux and macOS). You have nothing to
do. A banner then tells you what was actually ended, and what the machine
refused (protected process, or insufficient rights on this device group).

### Tips

- Right-click a process: **Copy name**, **Copy PID**, or
  **Search for this name** to show all its instances.
- To list and end processes, your account needs the "Console" right on the
  device group (see [Server requirements](Server-requirements)).

## System information

The system information sheet sums up the machine's hardware and operating
system.

To open it: right-click the machine, then **System information…**.

| Section | Contents |
|---|---|
| **Identity** | name, status, system, IP address, host, description |
| **Operating system** | name, version, build, architecture, domain, install date, last boot |
| **Processor** | model and number of cores |
| **Memory** | total, then the memory modules or the available memory |
| **Storage** | each disk: free space, size, percentage used |
| **Hardware** | manufacturer, model, serial number, BIOS |

- The **Identity** section comes from the server and shows up right away,
  even if the machine is offline. The other sections come from the agent.
- Every value can be selected and copied, a serial number for example.
- **Copy** puts the whole sheet on the clipboard, as text.
- **Refresh** queries the machine again.

## Share a link

A share link gives temporary access to the machine, **without a MeshCentral
account**. Anyone who has the link can use it: only send it to its recipient.

![Share access window for ACCT-02, new share form filled in](images/en/share-link.png)

To open it: right-click the machine, then **Share a link…**. The link is
created on the server: the machine can be offline at that time.

Under **NEW SHARE**:
1. **Guest name**: required. It appears in the server logs. In the
   screenshot: "Invoice Pro contractor".
2. **Valid for**: **1 hour**, **8 hours** (the default), **24 hours**,
   **7 days**, or **30 days**.
3. **Access granted**: **Remote desktop** (checked by default), **Terminal**,
   **Files**. At least one.
4. **Consent of the machine's user**: **Ask for permission (recommended)**,
   **Notify only**, or **No notification**.
5. **View only (the recipient cannot interact)**: set at creation, and cannot
   be changed afterwards.
6. **Create link**.

The **GENERATED LINK** section then appears:
- **Direct link**, with **Copy** and **Open**;
- **Embed code (iframe)**, with **Copy**, to show the session in an internal
  tool.

The **Embedding** options, **Reduce the interface (hide=15)** and
**Full-screen iframe (100%)**, change the link and code shown, without
creating the share again.

### Revoking a link

The **ACTIVE SHARES** section lists the machine's links, with their access
and expiry date.
1. Click **Revoke** next to the link.
2. Confirm: the link stops working immediately.

**Copy** copies an existing link again.

### Tips

- Check a single type of access, **Remote desktop** for example: MeshCentral's
  sharing page then does not show its navigation sidebar. A note in the
  window reminds you of this. A top bar (Connect button, status) still
  remains: the link cannot hide it.
- The iframe only displays if the server allows it (`allowFraming` and
  `allowedFramingOrigins`). The direct link works in all cases. See
  [Server requirements](Server-requirements).

## Open a URL on the machine

This action opens the remote machine's browser at an address.

1. Right-click the machine, then **Open a URL…**.
2. Complete the address, which already starts with `https://`. For example
   `https://intranet.example.com`.
3. Click **Open**.

A message at the bottom of the window confirms the address was sent. The
machine must be online, with an agent.

## MeshCentral web page

**Open the web page…** (Ctrl+Shift+W) opens the machine's page in the
MeshCentral web interface, in your browser. You find there the server
features that Mesh Control does not cover: logs, notes, group settings.

- The page opens even if the machine is offline.
- Ctrl+Shift+W targets the machine selected in the list, the one highlighted
  in the quick search palette, or the one shown in a remote desktop session.
- If no browser opens, the address is copied to the clipboard.

## Power

| Menu entry | Effect | Confirmation |
|---|---|---|
| **Wake up (Wake-on-LAN)** | sends a wake-up signal | no |
| **Restart…** | restarts the machine | yes |
| **Sleep…** | suspends the machine | yes |
| **Shut down…** | turns the machine off | yes |

- Restart, sleep, and shut down need the machine to be online, with an agent.
- When you hover over an offline machine, its row also shows a wake-up
  button.
- A message confirms the command was sent. The server confirms it received the
  command, not that the machine carried it out: watch the status dot.
- A machine that is shut down only comes back with Wake-on-LAN, or on site.

### On several machines

1. Select the machines: Ctrl+click, Shift+click, or Ctrl+A.
2. A bar appears below the list: "3 machines selected · 2 online". It offers
   **Wake up**, **Restart…**, and **Shut down…**. Right-clicking the selection
   also offers **Sleep…**.
3. Confirm. The confirmation lists the machines.

**Wake up** only targets the offline machines in the selection. The other
commands skip machines that are offline or have no agent, and say so.

For a whole folder: show the sidebar, right-click the folder, then
**Wake up offline machines (N)**. This entry does not exist on
**All machines**, so that a slip of the mouse cannot touch your whole fleet.

## Notify me when it is back

Mesh Control can tell you as soon as an offline machine reconnects.

![Device list: LAPTOP-03 awaited, with its bell; banner announcing that LAPTOP-02 is back online](images/en/notify-when-back.png)

To set the alert on an offline machine:
- right-click, then **Notify me when it is back**;
- or hover over the row and click the bell.

1. A bell replaces the status dot of the machine you are waiting for, here
   LAPTOP-03.
2. When a machine you are waiting for reconnects, here LAPTOP-02, a system
   notification tells you. If the window is open, a banner says it too:
   "“LAPTOP-02” is back online." LAPTOP-02's bell is gone: the alert has
   fired.

- On Windows, clicking the notification opens the machine's remote desktop.
- The alert fires only once, then clears itself.
- To remove it earlier: **Stop notifying me when it is back**, or the crossed
  bell when hovering.
- Several machines: select them, right-click, then
  **Notify me when they are back (N)**. For a folder: right-click the folder
  in the sidebar, then **Notify me when offline machines are back (N)**.
- Alerts are not saved: quitting Mesh Control clears them. Closing the window,
  on the other hand, keeps the app running in the notification area, if your
  settings say so.

## See also

- [Device list](Device-list): multiple selection, folder sidebar
- [Remote desktop](Remote-desktop): restarting from the session
- [Terminal and SSH](Terminal-and-SSH)
- [Quick search and tabs](Quick-search-and-tabs): the same actions from the
  palette
- [Practical guides](Practical-guides)
