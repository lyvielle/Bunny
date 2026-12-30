<p align="center">
  <img src="docs/images/banner.png" alt="Bunny" width="100%">
</p>

> [!WARNING]
> **Bunny is being superseded by [WebBunny](https://webbunny.app).** </br>
> This repository is no longer actively maintained

Bunny is a small, self-hosted cloud for your files. You run the server, your friends or team use a Windows app to upload and download, and anything can be shared with a public link. Files are stored encrypted, file names included, and only decrypted while they are being streamed to someone.

There is no public sign-up. You hand out license keys from a web admin panel, and each key ties one account to one PC.

<p align="center">
  <a href="#features">Features</a> &nbsp;·&nbsp;
  <a href="#a-closer-look">Screenshots</a> &nbsp;·&nbsp;
  <a href="#setting-up-your-own-server">Setup</a> &nbsp;·&nbsp;
  <a href="#keeping-your-data-safe">Backups</a>
</p>

<p align="center">
  <img src="docs/images/client-main.png" alt="The Bunny desktop client with a download in progress" width="100%">
</p>

## Features

<img src="docs/images/client-menu.png" alt="Right-click menu of a downloaded file" width="360" align="right">

**Desktop app (Windows)**
- Upload and download several files at once, with live speed, progress and time
- Files you already have locally are highlighted, and you can search the list
- Rename, delete and get details for any file, or jump to its local folder
- Large files are fine: everything is streamed, so a 5 GB video needs no more memory than a photo

**Sharing**
- Publish any file as a public link, with an end date if you want one
- Optionally lock a link with a password
- Images and videos get a preview page, and links show a preview in Discord and other chat apps
- Videos can be skipped through and interrupted downloads resumed

**Privacy**
- Every file, file name and setting is encrypted with keys created by your server on first start
- Files are decrypted on the fly while streaming, never written to disk in plain form
- Passwords are stored as slow, salted hashes

**Admin panel**
- Create licenses, give them end dates and free them up when someone changes PCs
- Block or delete accounts
- See every stored file, check that uploads are complete, unpublish or delete files
- Read server logs and user activity in the browser

## A closer look

<table>
  <tr>
    <td width="43%"><img src="docs/images/client-info.png" alt="File details"></td>
    <td width="57%"><img src="docs/images/client-publish.png" alt="Publishing a file"></td>
  </tr>
  <tr>
    <td align="center">File details</td>
    <td align="center">Publishing a file as a link</td>
  </tr>
</table>

### Shared links

<table>
  <tr>
    <td width="50%"><img src="docs/images/share-preview.png" alt="Public link with an image preview"></td>
    <td width="50%"><img src="docs/images/share-password.png" alt="Password protected link"></td>
  </tr>
  <tr>
    <td align="center">A public link with a preview</td>
    <td align="center">A password protected link</td>
  </tr>
</table>

### Admin panel

<p align="center">
  <img src="docs/images/admin-dashboard.png" alt="Admin dashboard" width="100%">
</p>

<table>
  <tr>
    <td width="50%"><img src="docs/images/admin-licenses.png" alt="Licenses"></td>
    <td width="50%"><img src="docs/images/admin-accounts.png" alt="Accounts"></td>
  </tr>
  <tr>
    <td align="center">Licenses</td>
    <td align="center">Accounts</td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/images/admin-files.png" alt="Stored files"></td>
    <td width="50%"><img src="docs/images/admin-logs.png" alt="Log viewer"></td>
  </tr>
  <tr>
    <td align="center">Stored files</td>
    <td align="center">Log viewer</td>
  </tr>
</table>

## Setting up your own server

### What you need

- A Linux machine with **Docker**
- A **domain or host name** that points to it, for example `files.example.com`
- **HTTPS** for that name. The desktop app only talks to the server over HTTPS (see [step 3](#3-put-it-behind-https))
- **Windows** PCs for the people using the desktop app

### 1. Write your settings

The server reads its settings from `appsettings.json`. The copy in this repository still lists the author's domains, so make your own:

```bash
mkdir -p /srv/bunny/data /srv/bunny/logs
cp Bunny/appsettings.json /srv/bunny/appsettings.json
```

Then change the `Domains` section to your host name:

```json
"Domains": {
    "CurrentDomain": "files.example.com",
    "TrustedDomains": [ "files.example.com" ]
},
```

| Setting | Environment variable | What it does |
|---|---|---|
| `Domains:CurrentDomain` | `Domains__CurrentDomain` | Your main host name. Used for share links and the admin setup link. **Required.** |
| `Domains:TrustedDomains` | `Domains__TrustedDomains__0`, `__1`, ... | Every host name the server is reachable under. A link opened on one of them stays on it. **Required.** |
| `UseCert` | `UseCert` | `true` makes Bunny serve HTTPS itself on port 443 with the certificate below. Default `false`. |
| `Cert:Path` | `Cert__Path` | Path to a `.pfx` certificate inside the container. Only used with `UseCert`. |
| `Cert:Password` | `Cert__Password` | Password of that certificate. |
| `UseHttps` | `UseHttps` | `true` redirects plain HTTP to HTTPS. Only useful together with `UseCert`. Default `false`. |

Environment variables override the file, which is handy for single values like the certificate password.

### 2. Build and start the server

```bash
git clone https://github.com/lyvielle/Bunny.git
cd Bunny
docker build -f Bunny/Dockerfile -t bunny .

docker run -d --name bunny --restart unless-stopped \
  -p 127.0.0.1:9000:8080 \
  -v /srv/bunny/data:/app/content \
  -v /srv/bunny/logs:/app/log \
  -v /srv/bunny/appsettings.json:/app/appsettings.json:ro \
  bunny
```

| Folder in the container | What's in it |
|---|---|
| `/app/content` | Settings, accounts, encryption keys and all uploaded files. **Back this up.** |
| `/app/log` | Daily log files, readable in the admin panel. |

The container listens on port `8080`. The example only opens it to the machine itself, so a reverse proxy can sit in front of it.

### 3. Put it behind HTTPS

Pick whichever fits your setup:

- **Reverse proxy (recommended).** Any proxy that handles certificates works: Caddy, nginx, Traefik, HAProxy, a tunnel service and so on. Two things matter:
  - pass the visitor's address in `X-Real-IP` or `X-Forwarded-For`, because sessions are tied to it. Bunny only trusts these headers when the proxy connects from the same machine or a private network.
  - allow large uploads. Each file is sent in a single request, so remove the body size limit (for example `client_max_body_size 0;` in nginx).

  With Caddy this is all it takes:

  ```
  files.example.com {
      reverse_proxy 127.0.0.1:9000
  }
  ```

- **Bunny serves HTTPS itself.** Set `UseCert` to `true`, put your `.pfx` file in the data folder, set `Cert__Path=/app/content/cert.pfx` and `Cert__Password`, and publish port 443 instead of 9000 (`-p 443:443`).

- **Private, behind a VPN.** If only you and people you trust should reach the server, keep it off the internet and use a VPN or mesh network such as Tailscale, NetBird, ZeroTier or plain WireGuard. You still need a certificate for the host name you use there, for example from your VPN's built-in HTTPS feature or one of the options above. Keep in mind that shared links then only open for people on the same network.

If a CDN or proxy in front of Bunny limits upload size, you can point uploads at a second host name without that limit (see `serverUploadAddress` below).

### 4. Create the admin account

On its first start the server writes a one-time link to `/srv/bunny/data/admin-once.txt`. It looks like `http://files.example.com/admin/once/...`. Open it in a browser (with `https://` if that's what you set up) and fill in:

- a username, email and password
- the **hardware ID** of the PC you will use the desktop app on. Get it by running `Bunny.exe --generate-hwid` from the app's install folder (`C:\ProgramData\Bunny`). It writes a `hwid-....txt` file to the folder you ran it from.

The link stops working once the account exists. From then on, sign in at `https://files.example.com/admin`. Your own license key is listed on the **Licenses** page, and you need it to sign in with the desktop app.

### 5. Install the desktop app

1. Run the installer from [`Bunny.Client/Output`](Bunny.Client/Output) (the newest `Setup Bunny ....exe`).
2. Point the app at your server. Create or edit `%LOCALAPPDATA%\Bunny\bunny.cfg`:

   ```json
   {
     "serverAddress": "files.example.com",
     "serverUploadAddress": "files.example.com"
   }
   ```

   Without this file the app connects to the author's server.
3. Start Bunny and register or sign in with an email, password and license key.

### Adding people

1. In the admin panel, open **Licenses** and click **New license**.
2. Send the license key to the person.
3. They install the app, point it at your server and choose **register**. Their account is now tied to their PC.

When someone gets a new PC, click **Unassign** on their license. They register again on the new PC with the same email, password and license key, and keep their account.

## Keeping your data safe

- Back up the whole data folder (`/app/content`). The `keys` folder inside it holds the encryption keys. **Without it, nobody can read the stored files, not even you.**
- Keep the data folder private. Anyone with both the keys and this source code can decrypt everything in it.
- Stop the container before restoring a backup.

## Building from source

- **Server:** `dotnet build Bunny/BunnySrv.csproj` (.NET 8 SDK). The Docker build above does this for you.
- **Desktop app:** open `Bunny.sln` in Visual Studio on Windows and build `Bunny.Client`. The installer is made with [Inno Setup](https://jrsoftware.org/isinfo.php) from `Bunny.Client/BunnySetup.iss`. To make your build connect to your server by default, change `ServerAddress` and `ServerUploadAddress` in `Bunny.Client/Models/BunnyConfig.cs`.
- **Tests:** `dotnet test Bunny.Tests`
