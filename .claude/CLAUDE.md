# Bunny: working notes for Claude

Read this first. It replaces re-reading the code. Keep it current when the code changes.

## Working rules (from the owner)
- Commit and push to `main` when a feature request is done, unless told otherwise.
- Commit with the owner's git identity (`lyvielle`, local git config / gh credentials). No `Co-Authored-By` line, no AI attribution.
- No em-dashes or other obvious AI tells in code, comments, docs or commit messages.
- Tests: `dotnet test Bunny.Tests` (xUnit, about 4 s). Run only what a change touches; the full suite after major changes.
- Ask the owner before big design or new-dependency decisions.
- No graphify output exists yet (`graphify-out/` absent). If one is generated, use it and keep it updated.
- Tools: `gh` (owner's credentials), `docker`, .NET SDK 10.0.114 (builds the net8.0 targets fine).

## Layout
- `Bunny.sln`: three projects.
- `Bunny/` = server, `BunnySrv.csproj`, namespace `BunnySrv`, ASP.NET Core net8.0, controllers plus Razor Pages. Version 1.2.4.5. Dockerfile here (build context = repo root).
- `Bunny.Client/` = WPF desktop client, `Bunny.csproj`, net8.0-windows (cannot build on this Linux box). InnoSetup script `BunnySetup.iss`, installers in `Output/` (tracked in git).
- `Bunny.Shared/` = DTOs shared by both: `HeaderNames`, `Requests/*Content`, `Responses/*`, `MediaDescriptor`, hex/byte extensions.
- `Bunny.Tests/` = xUnit tests for the media stream, config loader and model logic.
- Root: `README.md` (user-facing: features, screenshots, self-hosting steps; keep it non-technical, no AI remarks, never show the `/` home page, it is replaced live and will be removed). Images in `docs/images/`. `Bunny.zip` (364 MB, untracked, a repo snapshot): leave it alone. `Bunny/bunnysrv.tar` is tracked even though `.gitignore` lists it.

Build server: `dotnet build Bunny/BunnySrv.csproj` (about 5 s, 0 warnings at baseline).

## Server architecture
- `Program.cs`: registers controllers, Razor Pages, singleton `SecureSessionController`, NReco file logger (settings from `Logging:File`, files in `./log/`). Kestrel decodes request headers as UTF-8. On start: reads domains/UseHttps/UseCert into static `AppConfig`, fills in **only missing** keys in `keys.cfg`, loads every config (an unreadable config stops the start), writes `content/admin-once.txt` if no licenses exist, empties `content/tmp`. `/admin` redirects to `/admin/dashboard`.
- Persistence: no DB. `ConfigLoader<T>` loads/saves AES-CBC encrypted JSON, cached per T. Saves are atomic (`.tmp`, then `.bak` copy, then rename). Load falls back to `.bak` and throws if both fail (never returns an empty config for an existing file). Configs: `BunnyConfig` (`bunny.cfg`: Files + AccessDescriptors), `BunnyUserConfig`, `BunnyLicenseConfig`, `BunnyKeyConfig` (`keys/keys.cfg`, encrypted with the hardcoded `AppConfig.ConfigKey`).
- Keys in `keys.cfg`: FileKey/FileIV (configs), PublicPasswordKey/Offset (password pepper), MediaKey (media key version 1).
- **Media storage**: `BunnyFile.StorageName` + `KeyVersion`. Version 0 (legacy, all files before 2026-12): hardcoded `ConfigKey/ConfigIV`, no header, on-disk name derived from the file name (`MediaFileResolver.GetLegacyStorageName`), `StorageName` null. Version 1 (new uploads): random 32-hex `StorageName`, file = 16-byte random IV + AES-256-CBC under `MediaKey`. Rename only changes the config (a legacy file gets its derived name pinned in `StorageName`). `BunnyFile.StoragePath` / `OpenRead()` hide all of this. Existing media were deliberately **not** migrated (owner decision).
- Serving: `Utility/MediaReadStream` = seekable decrypting stream (decrypts only needed blocks, exact length from the last block's padding, `IsCorrupt` on bad padding). `Utility/MediaResponse.Serve` is the single path for api/download and all public/preview routes: checks integrity before the response starts (incomplete = corrupt or shorter than recorded size, gives 500 + reason), adds File-Size/File-Name (percent-encoded if non-ASCII), returns `FileStreamResult` with range processing.
- Upload: unique temp name, counts bytes, rejects if count != `File-Size` header, uniqueness enforced by `config.AddFile`.
- Sessions: `SecureSessionController`, in-memory, UTC, CSPRNG ids, `ExtendSession` = sliding (keeps alive N from now), `DestroySessions<T>(predicate)`. Desktop sessions bound to IP; web (admin) sessions bound to IP + User-Agent, cookie HttpOnly + SameSite=Strict.
- `RequestExtensions.GetIpAddress` trusts `X-Real-IP`/`X-Forwarded-For` only from loopback/private peers. `IsAdmin()` helper for admin APIs.
- Users: passwords `pbkdf2$<iter>$<hex>` (PBKDF2-SHA256 600k over peppered SHA-256), legacy hashes verified and rehashed on login. Admin passwords are stored as the hash of `ToSHA256Hash(password)` (server-side transform kept). Email lookups are case-insensitive.
- Licenses: `IsExpired` = has expiry and it is past. Login requires `license.UserId == user.UserID`. Register with an existing email + correct password + free license rebinds the user to the new HWID.
- Admin UI: `Pages/Shared/_AdminLayout.cshtml`, `wwwroot/css/admin.css`, `wwwroot/js/admin.js` (fetch helpers, toasts, `data-filter` table filter). Page models derive from `Pages/Admin/AdminPageModel` (`Authorize()`). Pages: dashboard, accounts, licenses, files (with integrity column), logs.

## HTTP surface
Desktop API (header `Auth-Token`, JSON payloads in custom headers from `HeaderNames.ContentNames`):
- `GET api/license/login` (header `Login-Content`), `GET api/license/register`, `POST api/license/extend`
- `GET api/read`, `POST api/upload` (multipart, header `File-Size`), `GET api/download` (header `File-Name`), `GET api/rename`, `GET api/delete`, `GET api/publish`, `GET api/unpublish`, `GET api/ping`
Public:
- Pages `/file` (PublicDownload), `/file/protected/access`; API `file/preview/id/{id}`, `file/preview/{fileName}`, `file/download`, `file/protected/download`, `POST file/protected/createsession`
- `/static/{fileName}`, `.well-known/discord`
Admin (Razor Pages under `Pages/Admin`, their API controllers live next to them):
- Pages `/admin` (redirect), `/admin/login`, `/admin/dashboard`, `/admin/accounts`, `/admin/licenses`, `/admin/files`, `/admin/logs`, `/admin/logs/view`, `/admin/once/{token}`
- API (form posts) `POST api/admin/login`, `api/admin/logout`, `api/admin/once`, `api/license/{update|unassign|create|delete}`, `api/admin/users/{block|unblock|delete}`, `api/admin/files/{delete|unpublish}`
- `PublishInfoContent`: the released WPF client sends the end date as `accessStartTime`; `accessEndTime` is accepted as an alias.

## Production (bunny-server, `ssh root@bunny-server`, over tailscale)
- Container `bunnysrv`, `127.0.0.1:9000->8080`, restart unless-stopped, mounts `/home/bunny/bunnysrv/bunnysrv_data -> /app/content` (cfg, keys, media, tmp, static, avatar) and, from S1 on, `/home/bunny/bunnysrv/logs -> /app/log`. Images as tars in `/home/bunny/images`.
- nginx (`/etc/nginx/conf.d/services/bunny-service.conf`) proxies cutebunny.io/.net/.de and upload.cutebunny.io, always sets `X-Real-IP $remote_addr`. Server TZ is UTC.
- Third-party consumers on the same host: bunny-interactive, bunny-tale (docker, dokploy).
- Data (2026-12-05): 299 GB, 763 media files, 172 GB free. Two media files are truncated uploads (on-disk 1507344 and 966672 bytes); they show as "Incomplete" in /admin/files and must be re-uploaded.
- S1 deployed 2026-12-05 (image `bunnysrv:s1`). Rollback material kept until the owner OKs removal: stopped container `bunnysrv-old` (restart=no), `/home/bunny/images/bunnysrv-pre-s1.tar`, `/home/bunny/bunnysrv/backup-2026-12-05/` (cfg, keys). Old logs copied to `/home/bunny/bunnysrv/logs/`.
- Deploy: build `docker build -f Bunny/Dockerfile -t bunnysrv:<tag> .`, `docker save`, scp, `docker load`, recreate with both mounts. Always back up `cfg/` and `keys/` first. Rollback caveat: the old server cannot read key-version-1 files or PBKDF2 passwords.

## Open points / residual risks
- `keys.cfg` is encrypted with a key that is in the source; anyone with the source and the data dir can decrypt everything.
- Media encryption is CBC without authentication.
- Behind Cloudflare, `X-Real-IP` is a Cloudflare edge IP unless nginx gets `real_ip` config.
- ASP.NET data protection keys live in the container (antiforgery only), they reset on recreate.

## README screenshots (scripts in `.claude/screenshots/`, local only, not committed)
- Admin and share-page shots come from a local dummy server: `dotnet publish Bunny/BunnySrv.csproj -c Release -o <dir>`, run it there with `ASPNETCORE_URLS=http://127.0.0.1:5077 Domains__CurrentDomain=files.example.com Domains__TrustedDomains__0=files.example.com`, then `seed.py` (one-time admin, 5 users, licenses, 10 uploads, 4 links, X-Real-IP from documentation ranges). Headless Playwright, viewport 1280 wide, send `X-Real-IP: 10.8.0.2` (admin session IP). Public pages load previews from `CurrentDomain`, so route `files.example.com` to the local port. Playwright's Chromium cannot play H.264.
- Windows client shots are the owner's old photos in `~/Pictures/Photos/Bunny`, edited with PIL (`edit.py` + `main/info/publish/menu.py`): Visual Studio debug bar painted out, file names, sizes, paths and the share domain replaced. Text is redrawn in Selawik (Microsoft's open Segoe UI substitute, from its GitHub release) at 4x and downsampled. The client cannot run on this box (WINE fails).
- Banner: `banner.html` (bunny-banner.jpg + client bunny-icon.png, Selawik), screenshot at 1280x400.
- Paths in the scripts point at the old scratch dir; adjust before reuse.
