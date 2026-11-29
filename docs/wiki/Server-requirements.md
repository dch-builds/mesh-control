This page explains what Mesh Control expects from your MeshCentral server, and what happens when an option is missing. It is mainly meant for the server administrator.

![Context menu of ACCT-01: SSH terminal, Processes, Share a link, Rename and System information depend on the server](images/en/device-menu.png)

Mesh Control contains no MeshCentral code: it talks to the server through its
published interfaces, like the web interface does. Several entries in a
machine's menu therefore depend on the server configuration and on your
account rights: **SSH terminal**, **Processes…**, **Share a link…**,
**Rename…** and **System information…**.

## Connecting to the server

- **HTTPS required.** Mesh Control always connects over HTTPS, then over a
  secure WebSocket (`wss://`). Enter the server name, followed by `:port` if
  it does not listen on port 443, for example `mesh.example.com:4430`.
- **Certificate.** A certificate trusted by the system is accepted as is. For a
  self-signed certificate, check **The server uses a self-signed certificate**
  on first launch (or **Allow a self-signed certificate** in the settings):
  Mesh Control then remembers that certificate and refuses any other one
  afterwards.
- **Account.** Mesh Control signs in with a regular MeshCentral account,
  username and password. It sees the same device groups as that account does
  in the web interface.
- **URL access key.** Mesh Control cannot pass an access key in the address
  (`?key=…`) yet. A domain that requires one refuses the connection with the
  message "This server requires a URL access key.".

## Features that depend on the server

| Feature | Server side | Otherwise |
|---|---|---|
| SSH terminal | `"ssh": true` in the domain section; SSH service running on the machine | "Unable to open an SSH session. Check that SSH is enabled on the server ("ssh": true in the domain config)." |
| Clipboard | `clipboardget` and `clipboardset` not disabled | Pasting falls back to typing character by character; getting the remote clipboard fails: "The machine did not return its clipboard." |
| Processes, system information | "Console" right on the device group | "The machine did not return the process list." or "The machine did not respond." |
| Embed code (iframe) of a share link | `"allowFraming": true` and `"allowedFramingOrigins"` in `config.json` | The browser blocks the iframe; the direct link works |
| Remembered computer for the second factor | `twoFactorCookieDurationDays` not zero (30 days by default) | The **Don't ask for a code again on this computer** box does not appear; the code is asked at every sign-in |
| Login token | `passwordRequirements.loginTokens` not disabled | The **Always trust this computer** button does not appear, or "The server refuses login tokens for this account." |
| Rename a device | right to modify the devices of the group | "You are not allowed to modify the devices in this group." |

## Details

### SSH terminal

The **SSH terminal** menu goes through the MeshCentral server, which reaches
the machine over SSH itself. You therefore need:

- SSH enabled for the domain (`"ssh": true`);
- an SSH service running on the machine, for example on `SRV-WEB01` or
  `SRV-BACKUP`.

If the service does not answer, the terminal shows "Timed out. Is the SSH
service running on the machine?" or "The server could not reach the machine
over SSH." See [Terminal and SSH](Terminal-and-SSH).

### Clipboard

Pasting into the remote desktop first writes the machine's clipboard
(`clipboardset`), then sends Ctrl+V. If the server refuses that write, Mesh
Control types the text character by character: pasting works, only more
slowly. Reading the remote clipboard (`clipboardget`) has no fallback. See
[Remote desktop](Remote-desktop).

### "Console" right

The process list and system information query the agent through console
commands. Without the "Console" right on the device group, the machine does not
answer. See [Machine tools](Machine-tools).

### Second factor

Mesh Control accepts the second factors the server offers: a code from an
authenticator app, and a code sent by email, text message or messaging when
the server can send one. A single send button is offered, for the first
channel available in that order.

To avoid typing a code at every sign-in:

- **trusted device**: the server gives a cookie valid for
  `twoFactorCookieDurationDays` days (30 by default). At 0, remembering is
  turned off;
- **login token**: a credential dedicated to the computer, with no second
  factor and no expiry. The user creates it in **Settings** › **Account**. It
  shows in "My Account" on the server, named "Mesh Control —" followed by the
  computer name, and can be revoked there.

A token opens a session like a password. If your security policy forbids it,
disable `passwordRequirements.loginTokens`.

### Consent of the machine's user

If the device group asks for the consent of the machine's user, the terminal
shows "Waiting for the machine's user to grant access…", then "Access denied
by the machine's user." or "The machine's user did not respond in time."
depending on the answer.

### IP address ban

After too many failed sign-ins, the server can temporarily ban the computer's
IP address: "Too many attempts — this IP is temporarily banned by the
server." Mesh Control does not retry a connection the server has refused, for
example for an invalid password: automatic reconnection therefore does not
keep trying until the address gets banned.

## Tips

- To check a server setting, compare with the web interface: Mesh Control sees
  the same machines and the same rights as the account.
- After changing `config.json`, MeshCentral must be restarted to apply it.

## See also

- [Installation and first launch](Installation-and-first-launch)
- [Terminal and SSH](Terminal-and-SSH)
- [Machine tools](Machine-tools)
- [Troubleshooting and FAQ](Troubleshooting-and-FAQ)
