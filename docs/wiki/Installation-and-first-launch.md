This page takes you from downloading Mesh Control to your first sign-in on your MeshCentral server.

![First launch: server address field, self-signed certificate check box and Continue button](images/en/first-run-server.png)

## Download Mesh Control

Versions are published on the
[Releases](https://github.com/dch-builds/mesh-control-releases/releases/latest)
page. Pick the file that matches your system:

| System | File | Use |
|---|---|---|
| Windows 64-bit | `MeshControl-win-Setup.exe` | Installer (recommended) |
| Windows 64-bit | `MeshControl-win-Portable.zip` | Portable version, no installation |
| macOS, Apple silicon | `MeshControl-osx-arm64-Setup.pkg` | Installer |
| macOS, Intel processor | `MeshControl-osx-x64-Setup.pkg` | Installer |

The application is self-contained: you don't need to install .NET first.

### Windows: installer

To install Mesh Control, run `MeshControl-win-Setup.exe`.

- Installing requires no administrator rights. The application goes into your
  profile, under `%LOCALAPPDATA%\MeshControl`.
- A shortcut is added to the desktop and to the Start menu.
- The installed version updates itself (see **Updates** below).

### Windows: portable version

To use the portable version, extract `MeshControl-win-Portable.zip` to a folder
of your choice, then start Mesh Control from that folder.

Settings and credentials are still saved in your Windows profile, as with the
installed version. Automatic updates are designed for the installed version:
use the installer if you want them.

### SmartScreen warning

Mesh Control is not digitally signed. On first launch, Windows may show the
SmartScreen screen "Windows protected your PC". To continue, click
**More info**, then **Run anyway**.

### macOS

Open the `.pkg` file that matches your Mac. As long as the application is not
signed with an Apple Developer ID certificate, macOS blocks the downloaded
installer. To open it anyway:

- right-click the file, then choose **Open**;
- or open **System Settings** › **Privacy & Security**, then click
  **Open Anyway**.

## First launch: the server address

On first launch, Mesh Control asks for the address of your server. No address
is filled in for you.

1. **Server address**: type the server name, for example `mesh.example.com`.
   Add `:port` if the server does not listen on the usual HTTPS port, for
   example `mesh.example.com:4430`. An `https://` prefix or a trailing slash
   pasted from the browser is removed.
2. **The server uses a self-signed certificate**: unchecked by default. Check
   this box only if the server certificate is not trusted by the system (see
   below). In the screenshot, it is checked for the demo server.
3. **Continue**: Mesh Control checks that the server responds ("Checking
   mesh.example.com…"), then shows the sign-in screen. If it fails, the
   message appears under the button: see
   [Troubleshooting and FAQ](Troubleshooting-and-FAQ).

### Self-signed certificate

With the option checked, Mesh Control remembers the certificate presented at
the first connection, then refuses any different certificate. Someone in the
middle of the network therefore cannot impersonate your server.

- A certificate trusted by the system is still accepted normally, and nothing
  is remembered.
- If the server certificate is renewed, the connection is refused with an
  explicit message. What to do is explained in
  [Troubleshooting and FAQ](Troubleshooting-and-FAQ).

## Sign in

![Sign-in screen for the mesh.example.com server, account alex.morgan](images/en/login.png)

- **Username** and **Password**: those of your MeshCentral account, for example
  `alex.morgan`.
- **Stay signed in on this computer** (checked by default): the password is
  remembered, encrypted for your Windows session (in the Keychain on macOS).
  The next time it starts, Mesh Control signs in on its own. Unchecked,
  nothing is kept: no password, no trust for this computer.
- **Sign in**: opens the session and shows the [device list](Device-list).
- **Change**: goes back to choosing the server (**Change server** screen).
  Switching to another server erases the remembered password and the trust
  given to this computer.

## Two-factor code

If your account requires a second factor, the server asks for it after the
password. The message "This account requires a two-factor code." appears
under the **Sign in** button and the sign-in screen expands:

![Sign-in screen with the two-factor code field](images/en/login-two-factor.png)

1. **Two-factor code**: enter the code from your authenticator app, or the one
   you received.
2. **Don't ask for a code again on this computer**: checked by default. The
   text below it gives the duration allowed by the server, for example "The
   server can remember this computer for 30 days. Settings then let you
   remember it with no time limit." The box only appears if the server allows
   remembering a computer. It is only enabled if **Stay signed in on this
   computer** is checked.
3. **Email me a code**: only present if the server can send a code. Depending
   on the server, it becomes **Text me a code** or **Send me a code by
   message**. Once the code is sent, the message "A code has just been sent to
   you. Enter it to continue." appears.
4. **Sign in**: checks the code and opens the session.

### Trusted device

When you enter the code with box 2 checked, the server gives Mesh Control a
"trusted device" cookie. The code is no longer asked on this computer for the
duration set by the server (30 days by default).

- When it expires, the server asks for a code again, once.
- The state is shown in **Settings** › **Account**, for example "This computer
  is remembered until 29/12/2026." (the date follows your system's regional
  format).
- If the server refuses to remember the computer, the message "The server does
  not allow remembering this computer." appears.

### Login token

The cookie eventually expires. But an automatic start, or a reconnection in the
middle of the night, cannot type a code. For these cases, create a login token
dedicated to this computer: it replaces the two-factor code and does not
expire.

![Server and Account sections of the settings pane](images/en/settings-account.png)

To create the token, sign in, open the settings (⚙ button at the top right),
then scroll down to the **Account** section. Markers 1 to 3 are described in
[Settings](Settings#server).

4. The state of this computer, under **Two-factor code**: "The two-factor code
   is asked at every sign-in.", "This computer is remembered until…" (as in the
   screenshot) or "This computer is trusted with no time limit".
5. **Always trust this computer**: creates the token. The message "This
   computer is trusted: no more codes to enter." confirms it. The token is
   named "Mesh Control —" followed by your computer name: that is the name it
   has in "My Account" on the server.
6. **Forget this computer**: removes the cookie and the token. The token is
   revoked on the server if the connection is open. Otherwise, the message
   says it still has to be revoked from "My Account" on the server.
7. **Sign out**: ends the session, erases the remembered password and removes
   the trust given to this computer. The token is revoked at the same time.

The **Always trust this computer** button only appears when the session is
open, the server accepts login tokens, and the session was not already opened
with a token.

> The token opens a session on its own, like a password. It is encrypted for
> your Windows session (Keychain on macOS). Revoke it if you no longer use this
> computer.

## Automatic start and notification area

![Quick search and Behavior sections of the settings pane](images/en/settings-behavior.png)

In **Settings** › **Behavior** (markers 1 and 2 are about
[quick search](Settings#quick-search)):

3. **Keep the application in the notification area** (checked by default): the
   window's close button minimizes Mesh Control instead of quitting it. The
   first time, a notification reminds you: "Mesh Control is still running".
   The application stays reachable with the quick search shortcut
   (Ctrl+Alt+W by default).
4. **Start with Windows**: Mesh Control starts when you sign in to Windows,
   minimized in the notification area. Its icon appears about twenty seconds
   later: this delay lets Windows finish starting up. No administrator rights
   are needed. The box is unchecked by default. It shows the actual state of
   the computer: in the screenshot, it is checked because automatic start was
   already on for the computer used.
5. **Start minimized in the notification area**: every time it starts, the
   window stays hidden and the connection is made in the background.

The notification area icon:

- double-click it to open the main window;
- right-click it for a menu: **Open Mesh Control**, **Quick search…** and
  **Quit**;
- its tooltip gives the number of machines online, for example "Mesh Control —
  16 machines online".

To really quit the application, use **Quit** in that menu.

> For an automatic start to sign in without you, check **Stay signed in on
> this computer** when you sign in. If your account requires a second factor,
> also create a login token (see above).

On macOS, the same settings are called **Keep the application in the menu
bar**, **Open at login** and **Start minimized in the menu bar**. The icon is
then in the menu bar.

## Updates

![Updates and Diagnostics sections of the settings pane](images/en/settings-updates.png)

1. **Check for updates at startup** (checked by default, unchecked in the
   screenshot): after signing in, Mesh Control checks whether a newer version
   exists.
2. **Check now**: runs the check right away. If nothing new is published, the
   message "Mesh Control … is up to date." appears.

Markers 3 to 5 are described in [Settings](Settings#diagnostics).

When a version is available, the "Mesh Control … is available" window opens.
It shows the installed version and the download size.

Under **What's new**, it shows what the new version brings, in the
application's language. If you skipped several versions, each one's changes
are listed under its number, newest first. Links open in the browser, and
**▶ Watch the animation** shows the feature in motion. **View the release
notes on GitHub** opens the version's full page. If GitHub doesn't answer, only
that link remains. What's new has been shown since version 1.5.3: an older
version doesn't show it before installing the next one.

- **Install now**: downloads the update, closes the application and restarts
  it. Only the differences with your version are downloaded. Your open
  sessions are interrupted.
- **Later**: this version is no longer offered at startup. **Check now**
  offers it again.

On a version that is not installed, **Check now** answers "Updates are only
offered on an installed version."

## Tips

- To change servers, click **Change** on the sign-in screen, or edit
  **Address** in **Settings** › **Server**.
- The date shown in the state of this computer comes from the duration
  announced by the server. Your administrator can shorten it or turn off
  remembering: see [Server requirements](Server-requirements).
- On Windows, settings are in `%APPDATA%\Mesh Control\`. The password, the
  cookie and the token are encrypted there for your Windows session.

## See also

- [Device list](Device-list)
- [Settings](Settings)
- [Server requirements](Server-requirements)
- [Troubleshooting and FAQ](Troubleshooting-and-FAQ)
