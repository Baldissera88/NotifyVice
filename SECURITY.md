# Security

## Supported versions

Security fixes go into a new release of the newest version. Older versions do not get fixes of their own.

| Version | Fixes |
|---|---|
| 3.0.x | Yes |
| 0.0.2 and earlier | No: update to the newest version |

NotifyVice updates itself from 3.0.0, from the status bar or Settings > Updates. On managed devices, deploy the new version with Intune or ConfigMgr and turn the update check off with the policy `DisableUpdateCheck`.

## Reporting a vulnerability

Please do not open a public issue, discussion or pull request for a vulnerability.

- Report it privately on GitHub: [Report a vulnerability](https://github.com/Baldissera88/NotifyVice/security/advisories/new) (the repository's Security tab, private vulnerability reporting).
- Or send an e-mail to dbal.itx@gmail.com, the address in the [LICENSE](LICENSE).

Say what is affected, the version, and how to reproduce it. Leave out real tenant IDs, tokens, tenant names, device names and user names; made-up ones are enough. When it is fixed, the release notes say so.

## What runs on a device

NotifyVice does not install anything on a device. A message is a remediation in Intune, and the Intune Management Extension runs it.

- The **detection script** carries the message. It runs as the signed-in user, in 64-bit PowerShell, shows the notification or the window once per user, and writes one line with the result. It always reports that nothing needs fixing.
- The **remediation script** is only `exit 0` and never runs.
- The detection script reads who is signed in, whether this message was shown before, and whether Windows uses light or dark mode. In the user's own profile it writes a record that the message was shown (`HKCU\Software\NotifyVice\Shown`), the sender name of the notification (`HKCU\Software\Classes\AppUserModelId\NotifyVice`), and the pictures of a brand in `%LOCALAPPDATA%\NotifyVice\Images`. It needs no administrator rights.
- You can read the exact script before you send it: **Test on this PC** runs it on your own PC, and `NotifyVice.exe /script <file>` writes it to a file.

## The trust model

- **Delegated permissions.** NotifyVice acts as the admin who signed in, with the Microsoft Graph permissions that [README](README.md#sign-in-and-permissions) lists, and only within what that admin's Intune role allows. It has no permissions of its own and no app secret.
- **No secrets are stored.** Tokens are kept in memory only. Nothing that signs in is written to the registry or to disk.
- **Browser sign-in uses PKCE on a loopback address.** NotifyVice listens on `http://localhost` on a free port for one sign-in, checks the state it sent, takes the code with a PKCE verifier that only it knows, and stops listening. If the browser cannot be used, it uses the device code flow instead.
- **A message is not a secret.** Everyone who can read remediations in the tenant can read the message, and the devices that run it can read it. Do not put passwords or personal data in a message.
- **Updates come from GitHub only.** NotifyVice downloads an update only from GitHub's own hosts, does not follow a redirect to any other host, and offers no pre-release.
- **Updates are checked twice.** The files are checked against the release's `SHA256SUMS.txt` after the download, and again, locked, just before the installer runs, so the file cannot be changed in between. A release without `SHA256SUMS.txt` is offered only as a download.
- **GitHub is trusted for updates.** `SHA256SUMS.txt` comes from the same release as the files, so it shows that a download is complete and unchanged on the way, not who made the release. The exe and the MSI are not code signed, and the build is attested instead: `gh attestation verify` shows that GitHub Actions built the file from this repository.
- **No update runs as SYSTEM or during setup.** There is no check and no install as SYSTEM, in Windows PE, during Windows setup or the Autopilot Enrollment Status Page, or while a task sequence runs.
- **Policies are read from HKLM.** Only administrators can write `HKLM\SOFTWARE\Policies\NotifyVice`, so a standard user cannot undo `DisableUpdateCheck`, `DisableUsageData`, `Layout`, `SignInMethod` or `GraphClientId`.
- **Reports are scrubbed.** Report a problem and Suggest a feature remove names, IDs, message texts and the PC, user and domain names, show the text, and send nothing by themselves.

## Checking a download

Each release has `SHA256SUMS.txt`, with one `<hash>  <file>` line for `NotifyVice.msi` and `NotifyVice.exe`. Download it from the [release page](https://github.com/Baldissera88/NotifyVice/releases/latest) with the file, then compare.

In PowerShell:

```powershell
$want = (Select-String -Path .\SHA256SUMS.txt -Pattern '  NotifyVice\.msi$').Line.Split(' ')[0]
$have = (Get-FileHash -Path .\NotifyVice.msi -Algorithm SHA256).Hash
if ($have -eq $want) { 'OK' } else { 'The hash does not match. Do not run this file.' }
```

On Linux or macOS, in the folder with the downloads:

```sh
sha256sum --check --ignore-missing SHA256SUMS.txt
```

To check that GitHub built the file from this repository:

```powershell
gh attestation verify .\NotifyVice.msi -R Baldissera88/NotifyVice
```

The release notes show the same hashes and the attestation command. The files are not code signed, so SmartScreen warns on the first start, and AppLocker or WDAC need them signed with your own certificate.
