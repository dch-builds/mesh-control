This page explains the most common Mesh Control error messages, their cause and what to do, then where to find the logs.

![Sign-in screen showing "Invalid username or password." under the Sign in button](images/en/login-error.png)

## Where messages appear

1. **Under the button** of the sign-in screen (or under **Continue** on first
   launch): server connection errors, in red.

- **In the header** of the main window, next to the server name: reconnection
  in progress ("reconnecting in 10 s…", orange dot) and keyboard shortcut
  conflicts.
- **In a dialog box**: actions that are not possible on a machine.
- **In the terminal** itself: messages from the agent.

## Connecting to the server

| Message | Cause | What to do |
|---|---|---|
| "This address is not valid." | The address typed does not look like a server name. | Type only the name, and the port if needed: `mesh.example.com` or `mesh.example.com:4430`. |
| "Server not found. Check the address and the network connection." | The server name does not match any address: typo, DNS, VPN not connected. | Check the spelling. Open the same address in a browser. |
| "Unable to reach the server. Check the network connection." | The name is known, but nothing answers: wrong port, firewall, server stopped. | Check the port and your network. |
| "Connection timed out." | The server took too long to answer. | Try again. If it persists, check the network or the proxy. |
| "The server certificate was rejected. If it is self-signed, turn on the matching option." | The certificate is not trusted by the system. | If it is self-signed, check **The server uses a self-signed certificate** (first launch) or **Allow a self-signed certificate** (**Settings** › **Server**). |
| "The server certificate has changed since the last connection: connection refused for security. […]" | The certificate presented is no longer the one remembered at the first connection. | See below. |
| "Enter the username and password." | One of the two fields is empty. | Fill them in. |
| "Invalid username or password." | The server refused the credentials. | Check them in the web interface. Mesh Control does not retry on its own, so your IP address does not get banned. |
| "Too many attempts — this IP is temporarily banned by the server." | Too many failed sign-ins from your IP address. | Wait until the ban ends, or ask the administrator to lift it. |
| "This server requires a URL access key. Add it in the server settings." | The MeshCentral domain requires a key in the address (`?key=…`). | Mesh Control does not let you enter this key yet. Check with the server administrator. |
| "This account is not allowed to use API clients." | A restriction set on this account by the server administrator. | Only the administrator can lift it. |
| "Verify the account's email address before signing in." | The server is waiting for you to confirm your email address. | Follow the link in the email sent by the server, then sign in again. |
| "The connection to the server was lost." or "The connection to the server was interrupted." | Network drop, computer asleep, proxy closing the session. | Nothing: Mesh Control reconnects on its own. The header shows "reconnecting in … s…". |

### The server certificate has changed

Mesh Control remembers the certificate of a self-signed server at the first
connection, and refuses any other certificate afterwards. A change can have two
causes: the certificate was renewed, or someone is intercepting the network.

1. Ask the administrator whether the certificate was renewed. If it was not,
   do not work around the warning.
2. If it was: open **Settings** › **Server**, uncheck **Allow a self-signed
   certificate**, then click **Save**. The remembered certificate is
   forgotten.
3. Open the settings again, check the box again, then click **Save**.
4. Sign in again: the new certificate is remembered in turn.

## Second factor

| Situation | Cause | What to do |
|---|---|---|
| "This account requires a two-factor code." | The account requires a second factor. | Enter the code: see [Installation and first launch](Installation-and-first-launch). |
| The code is asked again although the computer was remembered. | The trusted device cookie has expired or is no longer accepted by the server. Mesh Control forgets it. | Enter the code once, with **Don't ask for a code again on this computer** checked. |
| The code is asked at every sign-in. | **Stay signed in on this computer** was unchecked: nothing is kept. | Check it, along with **Don't ask for a code again on this computer**. |
| "The server does not allow remembering this computer." | The server has turned off remembering computers. | Use a login token, if allowed. |
| "The server refuses login tokens for this account." | Tokens are disabled on the server. | See [Server requirements](Server-requirements). |
| Automatic start stops at the code prompt. | Nobody is there to type the code. | Create a token: **Settings** › **Account** › **Always trust this computer**. |

If the token is revoked from the server, Mesh Control forgets it at the next
sign-in and falls back to the remembered password; the code may then be asked
again.

## While you work

| Message | Cause | What to do |
|---|---|---|
| "“ACCT-04” is offline." | The machine is not connected to the server. | Wake it up (**Wake up (Wake-on-LAN)**) or choose **Notify me when it is back**: see [Device list](Device-list). |
| "“…” has no agent installed: remote desktop is not available." | The device is declared in MeshCentral without an agent. | Install the MeshCentral agent on the machine. |
| "Unable to open an SSH session. […]" | SSH is not enabled on the server. | See [Server requirements](Server-requirements). |
| "Timed out. Is the SSH service running on the machine?" | The machine's SSH service does not answer. | Check the SSH service on the machine. |
| "The machine did not return the process list. […]" or "The machine did not respond. […]" | Missing "Console" right, or agent too old. | Check your rights on the device group and the agent version. |
| "The machine did not return its clipboard. […]" | Remote clipboard empty, feature disabled on the server (`clipboardget`), or agent too old. | Copy some text on the machine first, then try again. |
| "Waiting for the machine's user to grant access…" | The device group asks for the user's consent. | Wait for the answer. |
| "Access denied by the machine's user." or "The machine's user did not respond in time." | The user refused, or did not answer. | Let them know, then press Enter in the terminal to try again. |
| "Slow connection: the image is lagging behind." | The link is saturated. | Click **Switch to troubleshooting mode** in the banner: see [Remote desktop](Remote-desktop). |
| "You are not allowed to modify the devices in this group." | The server refused the rename. | Ask the administrator for this right. |

## Shortcut, startup and updates

| Message | Cause | What to do |
|---|---|---|
| "shortcut Ctrl+Alt+W unavailable (already in use)", in the header | Another application already uses this shortcut. | Pick another one in **Settings** › **Quick search**. |
| "Could not change automatic startup (registry access denied). The other settings are saved." | Windows refused to create the startup task (security policy, Task Scheduler disabled). | Check with your IT department. |
| "Updates are only offered on an installed version." | This copy of Mesh Control was not installed with the installer. | Install Mesh Control with `MeshControl-win-Setup.exe`. |
| "Failed: …", in the update window | The download or the installation failed. | Click **Later**, then try again with **Check now**. |

## Logs

Mesh Control writes a log for troubleshooting. To open it, click **Open the
log folder** in **Settings** › **Diagnostics**.

| System | Folder |
|---|---|
| Windows | `%LOCALAPPDATA%\Mesh Control\logs\` |
| macOS | `~/Library/Application Support/Mesh Control/logs/` |

- The current file is `mesh-control.log`. At 2 MB, it becomes
  `mesh-control.1.log`; the three previous files are kept.
- Each line carries the date, the level (`INFO`, `WARN`, `ERROR`, `DEBUG`) and
  the category in brackets. Log lines are written in French whatever the
  interface language.
- Each start begins with a header: Mesh Control, Windows and .NET versions.

### Detailed log

For a problem that is hard to pin down, check **Detailed log** in
**Settings** › **Diagnostics**, then click **Save**. The log then also records
protocol exchanges, without restarting. Reproduce the problem, collect the
log, then uncheck the box: the files grow quickly.

> Before sending a log to someone, read it through. It contains the server
> address, your account name, machine names, as well as your Windows user name
> and your computer name.

### Unexpected error

If an unforeseen error occurs, Mesh Control shows "An unexpected error
occurred" with its message. The application is still usable; the technical
details are saved in the log folder, whose path is shown in the dialog box.

## Frequently asked questions

**How do I quit Mesh Control completely?**
Right-click its icon in the notification area, then **Quit**. The window's
close button only minimizes it, as long as **Keep the application in the
notification area** is checked.

**The window does not show at startup.**
**Start minimized in the notification area** is checked, or Mesh Control was
started by the automatic start. Double-click the notification area icon.

**I changed the theme or the language, but nothing changes.**
Both apply the next time the application starts. Click **Restart now**, under
the setting.

**The state of the machines looks frozen.**
Click **Refresh**, at the top right. Mesh Control also reloads the list every
five minutes, when waking from sleep, when the network comes back and when
you come back to the window.

**Can I connect to several servers?**
Mesh Control connects to one server at a time. Changing servers erases the
remembered password and the trust given to this computer.

**Where are my credentials?**
On Windows, in `%APPDATA%\Mesh Control\settings.json`, encrypted for your
Windows session: another Windows account cannot read them. On macOS, in your
session's Keychain.

**How do I start over?**
First click **Sign out** (**Settings** › **Account**): the password is erased
and the token revoked. To also erase all settings, quit Mesh Control, then
delete `settings.json` in `%APPDATA%\Mesh Control\` (`settings-mac.json` in
`~/Library/Application Support/Mesh Control/` on macOS).

## See also

- [Installation and first launch](Installation-and-first-launch)
- [Settings](Settings)
- [Server requirements](Server-requirements)
- [Device list](Device-list)
