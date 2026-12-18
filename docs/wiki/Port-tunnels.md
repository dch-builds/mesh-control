A tunnel links a port on this computer to a port on the machine, or on a
device on its network, through the MeshCentral server. You then use your own
software as if you were on site: Windows Remote Desktop Connection, your
browser for the web interface of a router, a printer or a NAS, your SSH or
VNC client.

The port opens on a local address only (127.0.0.1, or a 127.x address of its
own for Remote Desktop on Windows): only this computer can use it, not the
other machines on your network.

## Open a tunnel

Right-click the machine in the list, then **Open a tunnel…**. The machine
must be online, with an agent.

![Open a tunnel dialog for FRONTDESK-01: web page of a printer at 192.0.2.40 on the machine's network, numbered items](images/en/tunnel-dialog.png)

1. **Service**: the kind of connection. It sets the usual remote port and the
   program that is launched (see the table below). For a Windows machine,
   Remote Desktop is suggested; otherwise, SSH.
2. **Destination**: **This machine**, or **A device on its network**.
3. The address of that device, as the machine sees it: here a printer at
   192.0.2.40. The field only appears for a device on the network.
4. **Port on this computer**: left empty, it is chosen automatically and
   stays the same from one time to the next for the same machine and service.
   If it is taken, another one is chosen. A port you set must be free.
5. **Launch the matching program**: opens the program that goes with the
   service right away.
6. **Remember for this machine**: the tunnel then reopens in one click (see
   [Remembered tunnels](#remembered-tunnels)).

You can change the **remote port**, for example for a web interface on port
8080.

| Service | Remote port | Program launched |
|---|---|---|
| Windows Remote Desktop (RDP) | 3389 | Remote Desktop Connection (Windows), Microsoft's Windows App (macOS) |
| Web page (HTTP) | 80 | the browser |
| Secure web page (HTTPS) | 443 | the browser |
| SSH | 22 | ssh in a console (Windows) or in Terminal (macOS) |
| VNC | 5900 | Screen Sharing (macOS); on Windows, the address is copied for your viewer |
| Other port | to enter | none: paste the address into your software |

A message confirms the tunnel with the address to use, for example
`127.0.0.1:52345`. If no program can open it, the address is copied: paste it
into your software.

> A secure web page reached through a tunnel often shows a certificate
> warning: the device's certificate does not carry the name 127.0.0.1.

## Open tunnels

As soon as a tunnel is open, a pill appears in the window header ("2
tunnels"). Click it to show the list of tunnels.

![Open tunnels panel under the header pill: an HTTPS web page with its traffic and a remembered remote desktop](images/en/tunnel-panel.png)

Each row shows the service, the machine, the address on this computer and the
destination, then the state: waiting for a connection, or the number of
active connections, with the amount sent and received. Its buttons:

- **☆ / ★**: remembers the tunnel for this machine, or forgets it (it stays
  open);
- **Launch**: opens the matching program again;
- **Give screen back** (RDP): gives the session back to the machine's screen
  right away;
- **Copy**: copies the address on this computer;
- **✕**: closes this tunnel.

**Close all** closes them all. Tunnels also close when you quit Mesh Control
and when you switch servers.

## Remembered tunnels

A remembered tunnel (**Remember for this machine** box, or the star in the
panel) reopens in one click, without going through the dialog again. If it is
already open, the same tunnel is used.

In the menu of a machine that has remembered tunnels, **Open a tunnel…**
becomes the **Tunnels** submenu: the remembered tunnels, **New tunnel…**,
then **Forget**.

![Menu of FRONTDESK-01, Tunnels submenu: Windows Remote Desktop (RDP), New tunnel…, then Forget](images/en/tunnel-menu.png)

A machine whose Remote Desktop tunnel is remembered also gets an **RDP**
button among its hover actions, and the **Windows Remote Desktop (RDP)**
action in the [quick search](Quick-search-and-tabs).

![FRONTDESK-01 row on hover: the RDP button, numbered 1, after Desktop, Terminal and Files](images/en/tunnel-rdp-button.png)

To forget a remembered tunnel without opening it: **Tunnels** › **Forget** ›
the tunnel, in the machine's menu (even offline). The full star ★ in the
panel does the same for an open tunnel.

Remembered tunnels belong to each saved server.

## Windows Remote Desktop (RDP)

**Session back on the screen.** On a desktop edition of Windows, an RDP
connection takes the session away from the machine's screen: the person on
site sees the lock screen. With **Give the session back to the machine's
screen when leaving RDP** (checked by default), Mesh Control gives it back to
the screen, unlocked, a few seconds after RDP closes, like
`tscon <session> /dest:console`. Nothing needs to be done on the machine. The
panel's **Give screen back** button does it on demand.

**Saved password.** Check **Remember me** in the Windows credentials window:
later connections no longer ask for it. On Windows, each machine's RDP tunnel
listens on a local address of its own (for example 127.89.209.240), always
the same: each machine keeps its own credentials.

**Remote Desktop turned off.** If the machine does not answer the RDP client,
Mesh Control offers to enable Remote Desktop: connections allowed and service
started, without touching the firewall, since the tunnel arrives through the
agent, on the machine itself. The connection then starts again by itself.
Windows Home does not accept Remote Desktop connections: Mesh Control says
so. The same command is in the terminal's **Commands** menu, under
Maintenance (see [Terminal and SSH](Terminal-and-SSH)).

> Windows Remote Desktop Connection shows a warning for each connection
> through the tunnel (unknown publisher): click **Connect**.

## Good to know

- Opening a tunnel requires the remote control (or relay) right on the
  machine. Guests of a share link cannot.
- A device on the network is reached by the machine: it must be reachable
  from it, at the address you enter.
- The traffic goes through the MeshCentral server: a heavy transfer goes
  through it too.
