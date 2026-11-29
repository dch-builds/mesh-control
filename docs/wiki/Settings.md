The settings pane gathers Mesh Control's preferences: remote desktop defaults, appearance, global shortcut, startup, server, account, updates and diagnostics.

![Settings pane open on the Remote desktop section](images/en/settings.png)

## Open, save, cancel

- To open the pane, click the ⚙ button at the top right of the main window
  ("Server and account settings"). The pane slides in from the right; the
  server address appears under its title.
- **Save** applies and keeps your changes.
- **Cancel**, the close button, the Esc key or a click on the dimmed list close
  the pane without saving anything.

A few settings don't wait for **Save**:

- **Language** and **Dark theme** are saved as soon as you change them;
- the buttons in the **Account** section, **Check now** and **Open the log
  folder** act immediately;
- **List density** is applied to the screen right away, so you can judge it,
  but is only kept with **Save**.

The sections come in this order: **Remote desktop**, **Appearance**, **Quick
search**, **Behavior**, **Server**, **Account**, **Updates**, **Diagnostics**.

## Remote desktop

"Values applied to each new session." A session that is already open keeps its
settings, and each one can also be changed during the session: see
[Remote desktop](Remote-desktop).

| Setting | Choices | Default |
|---|---|---|
| **Image quality** | **Troubleshooting — very slow link**, **Low — slow network**, **Balanced**, **High — sharp image**, **Fluid — video** | **Balanced** |
| **Frame rate** | from **5 fps** to **40 fps** | **10 fps** |
| **Image scale** | **100% — actual size**, **75%**, **50%**, **33%** | **100% — actual size** |
| **Fit the screen to the window** | check box | checked |
| **Opening sessions** | **Regular window**, **Windowed full screen (maximized)**, **Full screen** | **Regular window** |
| **Group sessions in tabs** | check box | checked |

- **Image quality**: **Troubleshooting** uses maximum compression, reduces the
  picture and limits the stream to 5 fps, to stay in control over a weak
  connection. **Fluid** sends 40 fps in good quality, to follow a video.
- **Frame rate**: above 30 fps, the agent and the network often become the
  limiting factor.
- **Image scale**: the agent encodes fewer pixels. This is the most effective
  setting on a slow link. It can also be changed per session, in the "⋯" menu
  of the toolbar.
- **Fit the screen to the window**: the picture of the remote screen adapts to
  the size of the window.
- **Opening sessions**: how a new remote desktop session is shown. In full
  screen, move the mouse to the top of the screen to slide the toolbar down;
  Ctrl+Shift+F exits.
- **Group sessions in tabs**: sessions open as tabs in a single window. The box
  is checked by default; it is unchecked in the screenshot. Uncheck it to open
  each session in its own window. The choice applies to new
  sessions. See [Quick search and tabs](Quick-search-and-tabs).

## Appearance

![Appearance section of the settings pane: language, dark theme and list density](images/en/settings-appearance.png)

"Language, theme and list density, for the whole application."

1. **Language**: **Automatic (system language)**, **Français** or **English**.
   The language changes the next time the application starts.

- **Dark theme**: for all application windows. The theme changes the next time
  the application starts.
- **List density**: **Compact**, **Normal** (default) or **Comfortable**.
  Compact mode shows more machines on screen.

After changing the language or the theme, a **Restart now** button appears
under the setting. If sessions are open, Mesh Control warns you first: "Open
sessions and windows will be closed. Restart now?"

## Quick search

![Quick search and Behavior sections of the settings pane](images/en/settings-behavior.png)

"Opens a search palette on top of your other applications."

1. **Enable the global shortcut** (checked by default): the shortcut opens the
   palette even when Mesh Control is in the background.
2. **Keyboard shortcut**: Ctrl+Alt+W by default. To change it, click the field
   ("Press the combination…"), then press the combination you want, with at
   least Ctrl, Alt, Shift or Win. The shortcut is shown at the top of the main
   window.

If another application already uses the shortcut, the header of the main
window says so: "shortcut Ctrl+Alt+W unavailable (already in use)". Pick
another one. The palette is described in
[Quick search and tabs](Quick-search-and-tabs).

## Behavior

Markers 3 to 5 of the previous screenshot.

3. **Keep the application in the notification area** (checked by default): the
   close button minimizes the application instead of quitting it. To quit,
   right-click the notification area icon, then click **Quit**.
4. **Start with Windows**: Mesh Control starts when you sign in to Windows,
   minimized in the notification area, about twenty seconds after you sign in.
   No administrator rights are needed. The box is unchecked by default. It
   shows the actual state of the computer: in the screenshot, it is checked
   because automatic start was already on for the computer used.
5. **Start minimized in the notification area**: the window stays hidden at
   startup and the connection is made in the background. Without a server
   address, the window opens anyway.

If Windows refuses the automatic start, the message "Could not change automatic
startup (registry access denied). The other settings are saved." appears under
the box.

## Server

![Server and Account sections of the settings pane](images/en/settings-account.png)

1. **Address**: the MeshCentral server name, followed by `:port` if it does not
   listen on the usual HTTPS port, for example `mesh.example.com`.
2. **Allow a self-signed certificate**: the certificate presented at the first
   connection is remembered; a different certificate will be refused
   afterwards. Unchecking the box and saving forgets the remembered
   certificate.

"Changing the address requires signing in again." After **Save**, a change of
address or of the certificate option closes the connection and returns to the
sign-in screen: "The server has changed: sign in again." Switching to another
server erases the remembered password and the trust given to this computer.

## Account

Markers 3 to 7 of the previous screenshot. The first line shows the account:
"Signed in as “alex.morgan”", or "No remembered account."

3. **Remember credentials**: "The password is encrypted for your Windows
   session." If you uncheck the box and save, Mesh Control erases the password,
   the trusted device cookie and the login token.
4. **Two-factor code**: the trust state of this computer.
   - "The two-factor code is asked at every sign-in."
   - "This computer is remembered until …": trusted device cookie, valid for
     the duration set by the server (in the screenshot: until 29/12/2026; the
     date follows your system's regional format).
   - "This computer is trusted with no time limit (token “…”).": login token.
5. **Always trust this computer**: creates a login token dedicated to this
   computer. It replaces the two-factor code and does not expire. The button
   only appears when the session is open and the server accepts tokens.
6. **Forget this computer**: removes the cookie and the token. The code will be
   asked again at the next sign-in.
7. **Sign out**: "Ends the session and erases the remembered password." A
   "Sign out?" confirmation lists the sessions that will be closed. The trust
   given to this computer is removed as well.

"A login token specific to this computer replaces the two-factor code and does
not expire. It can be revoked here, or from “My Account” on the server." The
second factor is detailed in
[Installation and first launch](Installation-and-first-launch).

## Updates

![Updates and Diagnostics sections of the settings pane](images/en/settings-updates.png)

1. **Check for updates at startup** (checked by default, unchecked in the
   screenshot): after signing in,
   Mesh Control checks whether a newer version exists and offers it.
   "Installing closes and restarts the application."
2. **Check now**: checks right away, and even offers a version you had put off
   with **Later**.

## Diagnostics

Markers 3 to 5 of the previous screenshot.

3. **Detailed log**: "Also records protocol exchanges. Larger files." The level
   changes as soon as you save, without restarting.
4. **Open the log folder**: opens the folder in File Explorer.
5. The Mesh Control version number, at the bottom of the pane.

Where the logs are and how to use them is described in
[Troubleshooting and FAQ](Troubleshooting-and-FAQ).

## On macOS

The pane is the same. A few labels change:

| Windows | macOS |
|---|---|
| **Keep the application in the notification area** | **Keep the application in the menu bar** |
| **Start with Windows** | **Open at login** |
| **Start minimized in the notification area** | **Start minimized in the menu bar** |
| "The password is encrypted for your Windows session." | "The password is kept in your session's Keychain." |

For the global shortcut, the modifiers are ⌃, ⌥, ⇧ and ⌘.

## Tips

- Turn on the **Detailed log** only while you reproduce a problem: the files
  grow quickly.
- For an automatic start that signs in without a code, combine **Start with
  Windows**, **Remember credentials** and **Always trust this computer**.

## See also

- [Installation and first launch](Installation-and-first-launch)
- [Remote desktop](Remote-desktop)
- [Quick search and tabs](Quick-search-and-tabs)
- [Server requirements](Server-requirements)
- [Troubleshooting and FAQ](Troubleshooting-and-FAQ)
