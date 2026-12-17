# Releasing NotifyVice

How a release is made. The author builds and tests on the PC, then publishes a GitHub release with only the release notes. Everything else is done by the [Build workflow](../.github/workflows/build.yml) on GitHub. Nothing is signed: the exe and the MSI are unsigned, and the build is attested instead.

## What you need

- Git and the [GitHub CLI](https://cli.github.com/) (`gh auth login` once), or the GitHub web page for the release.
- To check a build before you push: Mono and msitools for `build.sh`, `package.sh` and `tests/run.sh`, or Windows with .NET Framework 4.5 or later for `build.ps1`.
- Only to send a release to winget: the repository variable `WINGET_SUBMIT` set to `true` (Settings > Secrets and variables > Actions > Variables) and a repository secret `WINGET_TOKEN`, a classic GitHub token with the `public_repo` scope. Without the variable, no winget pull request is made and the manifests are only kept as an artifact.

## Steps

1. **Bump the version.** On a clean `main`:

   ```sh
   ./bump.sh 3.0.1
   ```

   or `.\bump.ps1 3.0.1` on Windows. It writes the version to `NotifyVice.wxs` with a new product code (the upgrade code stays, so the MSI upgrades the old version) and to `src/AssemblyInfo.cs`, and sets the build date in `src/AppInfo.cs` (the `BuildDate` line that About shows). In `README.md` it sets the version badge, the uninstall command and the detection product code. In `CHANGELOG.md` it adds a row to the At a glance table, a dated section with the product code, and the product code in the install table at the end. It refuses a version that is not higher than the current one.

2. **Write the changelog.** Fill in the new section in `CHANGELOG.md` in the same style as the others: one short sentence on the release, then New, Changed and Fixed. Write the highlights in the At a glance row too. This text is what users read.

3. **Build.** `./build.sh` must print `EXE_OK`, or `.\build.ps1` on Windows. `./package.sh` builds the exe and the MSI and must print `PACKAGE_OK`.

4. **Test.** `./tests/run.sh` must end with `ALL TESTS PASSED`. Go through the checklist below for anything that changed. Then commit and push:

   ```sh
   git commit -am "NotifyVice 3.0.1"
   git push
   ```

   The workflow runs on the push, builds and tests, and keeps `NotifyVice.exe`, `NotifyVice.msi` and `SHA256SUMS.txt` as an artifact of the run. Check that it is green before you publish.

5. **Sync the winget fork** (only when `WINGET_SUBMIT` is `true`). Before you publish, open [Baldissera88/winget-pkgs](https://github.com/Baldissera88/winget-pkgs) on GitHub and select **Sync fork**. The pull request that `wingetcreate` opens starts from the fork, so an old fork gives a pull request with conflicts or old files.

6. **Publish the GitHub release.** On GitHub, create a release with the tag `v<version>`, for example `v3.0.1`, on the pushed commit, with the title `NotifyVice 3.0.1`. In the description put only the release notes: the New, Changed and Fixed parts of the changelog section, without its title, date and table. Do not attach files, and do not write a *Verify this download* block or a *Deployment* table. Do not mark a normal release as a pre-release: NotifyVice asks GitHub for the latest release, which leaves pre-releases out, and the winget pull request is skipped for them.

   When the release is published, the workflow:

   1. Builds `NotifyVice.exe` and `NotifyVice.msi` with `package.sh`, and runs the tests.
   2. Reads the version and product code from the MSI. It stops when the tag and the version in `NotifyVice.wxs` differ.
   3. Writes `SHA256SUMS.txt` for the exe and the MSI.
   4. Signs a build provenance attestation for both files, so `gh attestation verify` can show that GitHub built them from this repository.
   5. Uploads `NotifyVice.exe`, `NotifyVice.msi` and `SHA256SUMS.txt` to the release.
   6. Rewrites the release description: a **Verify this download** block first, with the checksums and the commands `Get-FileHash` and `gh attestation verify`, and the commit; then **What's new** with your notes; then a **Deployment** table with the product code and the install and uninstall commands. NotifyVice reads the *What's new* part for its own update dialog and What's new page, so keep those headings as they are.
   7. Writes the winget manifests with `winget/manifests.sh` and keeps them as the `winget-<version>` artifact.
   8. Only when the repository variable `WINGET_SUBMIT` is `true`, and for a release that is not a pre-release, a second job submits the manifests to [microsoft/winget-pkgs](https://github.com/microsoft/winget-pkgs) with `wingetcreate`, which opens the pull request from the fork. It needs the `WINGET_TOKEN` secret. Without it, the job says so and stops. When the variable is not set, the job is skipped and the release is on GitHub only.

7. **Check the release.** Open the release page and read the description. Download the files and compare them:

   ```powershell
   Get-FileHash .\NotifyVice.msi -Algorithm SHA256     # compare with SHA256SUMS.txt
   gh attestation verify .\NotifyVice.msi -R Baldissera88/NotifyVice
   ```

   If a winget pull request was made, look at it and answer the questions of its checks. If the workflow failed, fix the cause, push, and run the workflow again from the **Actions** page. A release that has no `SHA256SUMS.txt` is offered to users only as a download, not as an update they can install from NotifyVice.

## Screenshots

The pictures in `README.md` and `docs/GUIDE.md` come from the app itself, with a made-up tenant (Contoso) and made-up messages. Take them again when the look of NotifyVice changes:

```sh
NotifyVice.exe --demo --theme vice --size 1400x860 --page compose --shot docs/images/compose-vice.png
```

The pictures the README uses are `welcome-vice.png` (`--page welcome`), `compose-vice.png` (`--page compose`), `sent-vice.png` (`--page sent`), `settings-vice.png` (`--page settings`), `newlayout-vice.png` (`--layout new --page home`) and `palette-vice.png` (`--page palette`). The other pages are `devices`, `activity`, `about`, `shortcuts`, `commandline` and `whatsnew`. Use `--theme light` and `--theme terminal` for the other themes. A run with `--shot` saves nothing to the registry and makes no update check; `--update available` (or `uptodate`, `noinstall`, `checking`, `failed`, `off`, `managed`) sets the version card. Look at each picture before you commit it, and remove pictures that no page links to.

## Before a release: checklist

Try these on a Windows PC for the parts the release changes, and at least. [TESTING.md](TESTING.md) has the longer checklist for a real tenant.

- [ ] Compose a message, press Test on this PC, and look at the notification and the window in each style.
- [ ] In a pilot tenant: send to one device now, and read the result in Sent. Send to a group, then Withdraw and Delete.
- [ ] Sign in with the browser, and with a code. Sign out and in again, and switch tenants.
- [ ] Copy for ticket, and paste the text into a mail. Export results as CSV (open it in Excel) and as an HTML report.
- [ ] Change the theme with the picker and with the theme button, in both layouts. Switch to the new layout and back, and open the command palette (Ctrl+K).
- [ ] Settings: search, change a setting, see it in Changed, and Reset it.
- [ ] Report a problem: the text shown has no tenant, device, group, user or brand name and no message text.
- [ ] Usage data: the question on a fresh profile, **What is sent**, turning it off, and the policy `DisableUsageData`.
- [ ] The MSI: a clean install, an upgrade over the previous release with NotifyVice open, and an uninstall.
- [ ] The update from the previous release, once published: Settings > Updates > Check now, then Install, with the MSI install and with a copy in a folder. NotifyVice opens again in the new version.
- [ ] The policies `DisableUpdateCheck`, `DisableUsageData`, `Layout`, `SignInMethod` and `GraphClientId` change what Settings shows, and the changed rows say **Set by your organization.**
- [ ] The release notes read well in What's new, and the At a glance row in `CHANGELOG.md` is filled in.
- [ ] Anything that failed is in the changelog or fixed before the release.
