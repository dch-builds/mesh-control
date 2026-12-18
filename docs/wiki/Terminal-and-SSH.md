The terminal opens a command line on the remote machine, through the
MeshCentral agent or over SSH, without leaving Mesh Control.

![Root Shell terminal on SRV-WEB01 after running systemctl status nginx and df -h](images/en/terminal.png)

## Two ways to open a terminal

| | **Terminal** | **SSH terminal** |
|---|---|---|
| Goes through | the agent installed on the machine | the MeshCentral server, which opens the SSH connection itself |
| Server side | nothing to configure | SSH enabled (`"ssh": true`), see [Server requirements](Server-requirements) |
| Machine | online, with an agent | online; no agent required |
| Credentials | none: rights come from the agent | an SSH account on the machine |
| **Commands ▾** menu | yes | no |
| Reconnecting | **Reconnect** or Enter | close and reopen |

To open a terminal:
- **Terminal**: right-click the machine, then **Terminal**. Or press Ctrl+T in
  the list, click the button that appears when you hover over the row, or
  press Ctrl+Shift+T from the remote desktop.
- **SSH terminal**: right-click the machine, then **SSH terminal**.

The session opens in a tab or in its own window, depending on your settings
(see [Quick search and tabs](Quick-search-and-tabs)).

## Terminal through the agent

![Admin Shell terminal on ACCT-02, Commands menu open on the Information submenu](images/en/terminal-commands.png)

1. **Shell**: the shell to open (see the table below). Switching shells
   reopens the session and clears the screen.
2. The shell's account: **⚡ SYSTEM** or **⚡ root** (the agent's rights, in
   orange), **⚡ logged-in user**, or **⚡ manual login**. Type `whoami` to
   check it on the machine.
3. **Desktop ▾**: the remote desktop of the same machine, docked in the
   terminal (see "Docked desktop" below).
4. **Commands ▾**: quick commands and your own commands (see below).
5. **Search**: search the scrollback.
6. **Reconnect**: reopens the session.

The toolbar also has **Paste**, **Copy**, and the ⛶ full-screen button. Next
to the machine name, a badge shows the session status: **Connecting…**,
**Connected**, or **Session closed**.

**Available shells**

| Shell | System | Context |
|---|---|---|
| **Admin Shell** | Windows | command prompt with the agent's rights (NT AUTHORITY\SYSTEM) |
| **Admin PowerShell** | Windows | PowerShell with the agent's rights |
| **User Shell** | Windows | command prompt in the logged-in user's context |
| **User PowerShell** | Windows | PowerShell in the logged-in user's context |
| **Root Shell** | Linux, macOS | shell with the agent's rights (root) |
| **User Shell** | Linux, macOS | shell in the logged-in user's context |
| **Login Shell** | Linux, macOS | login prompt in the console, as on a physical console |

With **Login Shell**, nothing is open in advance: the machine shows its login
prompt (`login:`). Type the username, press Enter, then the password, and
press Enter. You then work with that account's rights.

**Agent messages**

Mesh Control writes its own messages in gray, after a chevron (»):
- "Waiting for the machine's user to grant access…": the device group asks for
  the user's consent.
- "Access denied by the machine's user." or "The machine's user did not
  respond in time."
- "No output from the machine yet…": the terminal stayed silent for a few
  seconds. Press Enter to show the prompt again, or switch to another shell.

## SSH terminal

![SSH credentials banner in the SSH terminal of SRV-WEB01, username admin and password entered](images/en/ssh-login.png)

When the session opens, the status shows **Authentication required** and the
**SSH credentials** banner appears:

1. **Username**: the SSH account on the machine, for example `admin`.
2. **Password**.
3. **Remember on the server**: saves the credentials on the MeshCentral
   server, not on your computer. Later sessions connect without asking.
4. **Sign in**, or press Enter.

If the server stores an SSH key for this machine, only the **Passphrase**
field is shown.

If it fails, the banner comes back with the reason:
- "Authentication failed — check the username and password."
- "Timed out. Is the SSH service running on the machine?"
- "The server could not reach the machine over SSH."

The SSH terminal toolbar has **Desktop ▾**, **Paste**, **Copy**, **Search**,
**Clear** (screen and scrollback), and ⛶. The **Commands ▾** menu and the
**Reconnect** button only exist in the terminal through the agent.

## Quick commands

The **Commands ▾** menu (Ctrl+Shift+K, or right-click, then **Commands…**)
offers common troubleshooting commands. They are written for the open shell:
cmd, PowerShell, or Linux and macOS.

| Submenu | Examples |
|---|---|
| **Folders** | **User folder**, **Desktop**, **Downloads**, **Documents**, **Users (C:\Users)**; on Linux, **Home folder**, **Logs (/var/log)** |
| **Information** | **Logged-in users**, **Disk space**, **Top processes by memory**, **Installed software**, **Recent system errors** |
| **Network** | **Network configuration**, **Test Internet access (ping)**, **Test DNS resolution**, **Listening ports** |
| **Maintenance** | **Check system files (SFC)**, **Restart the print spooler**, **Clear the print queue**, **Restart in 5 minutes**, **Cancel a scheduled shutdown**, **Enable Remote Desktop (RDP)** |

- A command followed by "…" is **only typed**: check it, then press Enter.
  This applies to anything that changes the machine.
- Each command's tooltip shows the exact text that is sent.
- On Windows, the user folders point to the user logged in at the console,
  even from an **Admin Shell** running as SYSTEM. OneDrive is taken into
  account.
- On Linux, the line being typed is cleared before the command is sent.

### Your own commands

Your own commands appear at the top of the same menu, under **My commands**.
Only those for the open shell are listed.

To add one:
1. Open **Commands ▾**, then **Add a command…**. If text is selected in the
   terminal, the entry becomes **Add the selection to my commands…** and
   starts from that text.
2. In the **My commands** window, fill in the **Label**, the **Shell**
   (**All shells**, **Windows — command prompt (cmd)**,
   **Windows — PowerShell**, or **Linux / macOS**), and the **Command**.
3. Check **Run directly** to send it with Enter. Leave it unchecked for
   anything that changes the machine.
4. Click **Save**.

To edit, delete, or reorder them: **Commands ▾**, then
**Manage my commands…**.

- A command can span several lines: each line is sent with Enter, except the
  last one if the command is only typed.
- Without a label, the first line of the command is used instead.
- Commands are saved in your settings, on this computer.

## Selecting, copying, and pasting

- **Select**: drag with the mouse. Double-click selects a word, paths and
  addresses included; triple-click selects a line.
- **Copy**: Ctrl+C copies the selection. With no selection, Ctrl+C interrupts
  the running command, as usual. The **Copy** button and Ctrl+Shift+C copy the
  selection, or the whole terminal, scrollback included, if nothing is
  selected.
- **Paste**: the **Paste** button, Ctrl+Shift+V, or a middle-click.

Pasting is protected. If the shell supports it (bash, zsh, PSReadLine), the
text arrives as one block and nothing runs before you press Enter. Otherwise,
pasting several lines asks for confirmation first: each line would run as soon
as it is received.

Right-clicking in the terminal gathers these actions: **Copy**, **Paste**,
**Copy all**, **Commands…**, **Search…**, **Clear screen**, the text size, and
**Reconnect**. **Commands…** and **Reconnect** only appear in the terminal
through the agent.

## Scrollback and search

The scrollback keeps 5,000 lines.
- Scroll up with the mouse wheel, Shift+Page Up, and Shift+Page Down.
- Ctrl+Shift+Home and Ctrl+Shift+End jump to either end.
- A scrollbar appears on the right edge as soon as you scroll up. Any
  keystroke brings you back to the bottom.

To search the scrollback:
1. Click **Search**, or press Ctrl+Shift+R.
2. Type the text. Matches are highlighted as you type, ignoring case, with a
   match counter.
3. Enter goes to the next match, Shift+Enter to the previous one.
4. Esc closes the search.

## Text size

- Ctrl+mouse wheel, or Ctrl+Shift+Plus and Ctrl+Shift+Minus.
- Ctrl+Shift+0 restores the default size.
- Or right-click: **Larger text**, **Smaller text**, **Default size**.

The chosen size applies to later terminals, through the agent and over SSH.

## Full screen

The ⛶ button or Ctrl+Shift+F switches the session to full screen: the toolbar
disappears. A reminder shows how to exit: Ctrl+Shift+F. Esc stays available
for the shell.

## Docked desktop

The remote desktop can open as a thumbnail docked in the bottom-right corner
of the terminal: you keep the machine's screen in sight while you type.

1. Click **Desktop ▾**, then **Dock at the bottom right of the terminal**. Or
   press Ctrl+Shift+D.
2. The keyboard goes where you clicked last: to the terminal, or to the
   desktop after a click on the remote screen. The thumbnail's frame turns
   blue when the desktop has the keyboard.
3. To enlarge the thumbnail, drag its top-left corner. The size is
   remembered.

- Ctrl+Shift+D then collapses the thumbnail to its header, and restores it.
  Double-clicking the header also collapses it. While collapsed, it stops
  receiving images.
- **Desktop ▾**, then **Open in a tab** (or **Open in a window**, depending on
  your settings) shows the desktop full size without dropping the connection.
  Ctrl+Shift+F in the thumbnail does the same.
- **Desktop ▾**, then **Close the remote desktop** closes the thumbnail.
  Closing the terminal also closes the docked desktop.

## Reconnecting

**Terminal through the agent.** When the session closes, the status changes to
**Session closed** and the **Reconnect** button is highlighted. You can still
read, copy, and search the output. To reopen the session:
- press Enter;
- or click **Reconnect**;
- or right-click, then **Reconnect**.

Reconnecting restarts the shell and clears the screen.

**SSH terminal.** The reason for closing is shown in red. Close the tab, then
open **SSH terminal** again from the list. If the credentials are remembered on
the server, you are connected right away.

## Tips

- On a Mac, the Ctrl+Shift shortcuts also work. ⌘C, ⌘V, ⌘F (search), and ⇧⌘K
  (commands) are added; Ctrl+C always interrupts the command there.
- Want to keep a command at hand? Select it in the terminal, then
  **Commands ▾**, **Add the selection to my commands…**.
- SSH does not go through the agent: a machine without an agent can still be
  reached with **SSH terminal**, if the server can reach it over the network.

## See also

- [Remote desktop](Remote-desktop)
- [Machine tools](Machine-tools)
- [Keyboard shortcuts](Keyboard-shortcuts)
- [Server requirements](Server-requirements)
- [Practical guides](Practical-guides): working on a Linux server over SSH
