Seven common situations, step by step. Each guide links to its reference page
for the details.

- [Helping a user over a slow connection](#helping-a-user-over-a-slow-connection)
- [Checking the screens of several computers at once](#checking-the-screens-of-several-computers-at-once)
- [Sending a file to several computers](#sending-a-file-to-several-computers)
- [Waking up a folder's machines in the morning](#waking-up-a-folders-machines-in-the-morning)
- [Getting notified when a laptop is back](#getting-notified-when-a-laptop-is-back)
- [Working on a Linux server over SSH](#working-on-a-linux-server-over-ssh)
- [Giving a contractor temporary access](#giving-a-contractor-temporary-access)

## Helping a user over a slow connection

LAPTOP-01 belongs to a remote worker on a weak connection: the remote desktop
image lags and the mouse no longer keeps up.

![LAPTOP-01 remote desktop in Troubleshooting mode, Sharp image button in the toolbar](images/en/remote-desktop-troubleshoot.png)

1. Open the remote desktop of LAPTOP-01: double-click the row, or press Enter.
2. In the toolbar's quality list, choose **Troubleshooting**. The frame rate
   list switches to **5 fps**, grayed out, and a text on the right of the bar
   reminds you of the **Sharp image** shortcut. If Mesh Control
   detects a saturated link, a banner, "Slow connection: the image is lagging
   behind.", also offers **Switch to troubleshooting mode**.
3. To read some text, an error message for example, click **Sharp image**, or
   press Ctrl+Shift+R. The screen arrives once in good quality: the text stays
   readable as long as it does not change.
4. Once the problem is solved, go back to your usual quality in the same list,
   **Balanced** for example.

In troubleshooting mode, compression is at its maximum, the frame rate is
limited to 5 fps, the image is scaled down to about 1,280 pixels wide, and only
one screen is sent from a machine with several monitors.

For details: [Remote desktop](Remote-desktop). The default quality of new
sessions is set in [Settings](Settings).

## Checking the screens of several computers at once

After the Invoice Pro update, you need to make sure the software displays
correctly on every Accounting computer.

![Grid of the desktops of ACCT-01, 02, 03 and 05](images/en/sessions-grid.png)

1. In the list, select ACCT-01, then Shift+click ACCT-05. You can also
   right-click the **Accounting** folder and choose
   **Open remote desktops of online machines (4)**.
2. Press Enter, or click **Open**, then **Open remote desktops on 4 machines**.
   ACCT-04, offline, is skipped.
3. The four desktops open in tabs. Press Ctrl+Shift+G: they are shown
   together, in a grid.
4. One computer needs attention? Double-click its tile: its desktop comes back
   full size. For a single click without leaving the grid, use the keyboard
   button of its header instead, "Take control of this desktop without
   leaving the grid".
5. Once you are done, Shift+click the last tab, then click a cross: all the
   tabs close at once.

In the grid, each computer sends a scaled-down image, at 5 frames per second
at most: watching several screens does not saturate the link.

For details: [Quick search and tabs](Quick-search-and-tabs) and
[Device list](Device-list).

## Sending a file to several computers

The new printer driver, `printer-driver-v5.2.zip`, must reach ACCT-01, ACCT-02,
and ACCT-03.

![Send files window: one file, three devices checked, Windows destination, Send to 3 devices button outlined](images/en/send-files-multiple.png)

1. In the list, click ACCT-01, then Ctrl+click ACCT-02 and ACCT-03.
2. In the bar that appears below the list, click **Send files**.
3. Step 1 of the window, **Files**: click **Add files…**, or drag the file into
   the drop area.
4. Step 2, **Devices**: the three machines are already checked. Check others
   if needed; offline machines are not listed.
5. Step 3, **Destination**: check the target folder. Mesh Control suggests the
   last folder used, initially `C:\Users\Public\Downloads` for Windows and
   `/tmp` for Linux and macOS. Here, only the **Windows** field is shown:
   the three machines run Windows. Leave
   **Create the folder if it does not exist** checked. An existing file with
   the same name is replaced.
6. Click **Send to 3 devices**, outlined in the screenshot. Progress is shown machine by machine, four
   machines at a time.
7. If a machine fails, **Retry failed** sends again. It resumes after the files
   already received.

Other ways to start: drag the file from File Explorer onto a machine in the
list, or right-click a folder in the sidebar, then
**Send files to online machines (N)**.

For details: [Files and transfers](Files-and-transfers).

## Waking up a folder's machines in the morning

The Accounting computers are turned off at night. When the team arrives, you
wake them up in one go.

![Sidebar shown, Accounting folder menu open on Wake up offline machines (3)](images/en/folder-wake-menu.png)

1. Show the folder sidebar: the **Show the sidebar** button, at the top
   right of the list.
2. Right-click the "Accounting" folder.
3. Choose **Wake up offline machines (3)**. The number is the count of offline
   machines in the folder.
4. A message confirms it: "Wake-up signal sent to 3 machines." The status dots
   turn green as the machines come back.
5. To be told when they are all there: right-click the folder, then
   **Notify me when offline machines are back (3)**.

- **Pin to the top of the pane**, in the same menu, keeps the folder at the
  top of the sidebar.
- Without the sidebar: turn on the **Offline** chip, press Ctrl+A, then click
  **Wake up** in the selection bar.
- Waking up relies on Wake-on-LAN: it only works if the machine and its
  network allow it.

For details: [Machine tools](Machine-tools), "Power" section, and
[Device list](Device-list).

## Getting notified when a laptop is back

LAPTOP-02 has been offline since yesterday. You need to work on it as soon as
its user turns it back on.

![Device list: bell on LAPTOP-03, banner announcing that LAPTOP-02 is back online](images/en/notify-when-back.png)

1. Find LAPTOP-02 in the list: press Ctrl+F, then type `laptop`.
2. Hover over its row and click the bell. Or right-click, then
   **Notify me when it is back**.
3. A message confirms the alert, and a bell replaces the machine's status dot.
4. Carry on with your work. You can close the window: Mesh Control stays in the
   notification area. Do not quit it: the alert would be lost.
5. When the laptop reconnects, a notification tells you. On Windows, click it:
   the remote desktop of LAPTOP-02 opens.

The alert fires only once. In the screenshot, LAPTOP-03 is still awaited,
with its bell (mark 1); LAPTOP-02 has just come back, as the banner says
(mark 2).

For details: [Machine tools](Machine-tools), "Notify me when it is back"
section.

## Working on a Linux server over SSH

The intranet, hosted on SRV-WEB01, no longer responds. You check the web server
over SSH.

Requirement: SSH enabled on the MeshCentral server (see
[Server requirements](Server-requirements)).

![SSH terminal of SRV-WEB01, SSH credentials banner filled in](images/en/ssh-login.png)

Right-click SRV-WEB01, then **SSH terminal**. The window opens with the
**Authentication required** label and the **SSH credentials** banner:

1. Enter the **Username**, here `admin`.
2. Enter the **Password**.
3. If you often come back to this server, check **Remember on the server**:
   later connections will not ask again.
4. Click **Sign in**, or press Enter.
5. Check the service: `systemctl status nginx`. Then the disk space: `df -h`.
6. If needed, restart the service: `sudo systemctl restart nginx`.
7. To find an error in a long output, press Ctrl+Shift+R and type the word
   you are looking for.
8. Done? Type `exit`: the session closes.

No SSH on the MeshCentral server? Open **Terminal** instead, through the agent,
with the **Root Shell** shell: it has root rights without credentials, and its
**Commands ▾** menu offers **Failed services** and **Errors since startup**.

For details: [Terminal and SSH](Terminal-and-SSH).

## Giving a contractor temporary access

The vendor of the Invoice Pro software needs to work on ACCT-02 this
afternoon. They have no MeshCentral account.

![Share access window for ACCT-02, guest Invoice Pro contractor, valid for 8 hours](images/en/share-link.png)

Right-click ACCT-02, then **Share a link…**. Under **NEW SHARE**:

1. **Guest name**: "Invoice Pro contractor". It will appear in the server
   logs.
2. **Valid for**: **8 hours**, the length of the job.
3. **Access granted**: leave only **Remote desktop**. Add **Files** if they
   need to drop off an update.
4. **Consent of the machine's user**: keep
   **Ask for permission (recommended)**. The person sitting at ACCT-02 accepts
   the connection to their screen.
5. **View only (the recipient cannot interact)**: leave it cleared for a
   repair job. For a simple demonstration, check it: the contractor sees the
   screen but cannot act on it.
6. Click **Create link**, then **Copy**, next to **Direct link**. Send the link
   to the contractor, and to them only.
7. Once the job is done, click **Revoke** next to the link, under
   **ACTIVE SHARES**. Otherwise, the link expires on its own at the end of its
   validity.

For details: [Machine tools](Machine-tools), "Share a link" section.
