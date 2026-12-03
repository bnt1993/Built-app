# Checking Pro V1 (pilot)
Windows desktop wrapper for the existing Checking.html. No central web server.

1. Copy config.example.json to an administrator-writable, employee-readable network folder. Set actual UNC paths and whoami identities. Employees connect to that config on first launch.
2. IT must prepare separate redacted public feeds (including history, database and all derived price fields), deny employee access to private feeds using SMB/NTFS ACLs, and restrict configuration writes. Missing public feeds fail closed. The app is not a substitute for filesystem ACLs.
3. Create Requests folder and provision each user's SHA256(lowercase whoami) .json file with per-user write/read and admin read permissions. Atomic replacement requires suitable directory permissions; validate ACLs with IT. Do not grant users unrestricted modification of other users' files. Request identity metadata is not tamper-proof. One app instance per account recommended; simultaneous instances may overwrite each other.
4. Existing requests are synchronized on each save, with the shared file authoritative on startup. Existing browser-local requests are not migrated automatically. Admin can view/filter/export CSV. The original 500-row cap remains.
5. Build via workflow or install requirements and run python Checking-Pro/main.py from repo. WebView2 runtime required. No Python installation needed for packaged EXE.

Pilot limitations: no SQLite cache, offline queue, admin audit log, status approval workflow or automatic public-feed generation yet. Validate actual SAP sources and network ACLs on Windows before production. The original HTML is unchanged.

## Consolidated reporting file
Admin startup and the admin Refresh button regenerate `Request_Total.json` beside the packaged EXE (repository root in source mode). JSON UTF-8 object: schema_version, updated_at (UTC ISO 8601), total, rows (original request fields plus windows_user), errors, complete. Atomic replacement preserves the previous snapshot when source files fail validation. Use a shared EXE folder if a single common report is needed; restrict its ACL so only authorized admins can write the snapshot and authorized report readers can read it. A local EXE copy produces a local snapshot. Employee saves do not trigger a refresh; admin must reopen or refresh. No server is required.

Reports: Admin-only /reports confirms requests as Received or Transfered and saves Optimain.json, or rejects without a report. WH is manual. Status files live under Requests/Status, with admin-only write and per-user read ACLs required. Use one active admin writer; cross-process locking and crash recovery across report/status files are not implemented. Admin polls every 5 seconds with Windows sound for new pending requests; employees poll every 10 seconds. CSV export available. Test on actual Windows/network before deployment.
