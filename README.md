<p align="center">
  <img src="docs/images/logo.png" alt="NotifyVice logo" width="112">
</p>

<h1 align="center">NotifyVice</h1>

<p align="center">
  Send messages to Windows devices in Microsoft Intune, and see who showed and confirmed them.
</p>

<p align="center">
  <img alt="Version 3.2.0" src="https://img.shields.io/badge/version-3.2.0-005fb8">
  <a href="../../actions/workflows/build.yml"><img alt="Build" src="../../actions/workflows/build.yml/badge.svg"></a>
  <img alt="Windows 10, 11 and Server 2016 or later" src="https://img.shields.io/badge/Windows-10%20%7C%2011%20%7C%20Server%202016%2B-0078d4">
  <img alt=".NET Framework 4.5 or later, included in Windows" src="https://img.shields.io/badge/.NET%20Framework-4.5%2B%20(in%20Windows)-512bd4">
  <img alt="No dependencies" src="https://img.shields.io/badge/dependencies-none-0f7b0f">
  <a href="LICENSE"><img alt="Vice Tools License" src="https://img.shields.io/badge/license-Vice%20Tools%20License-6b4fbb"></a>
</p>

![NotifyVice showing a message written for Contoso, with the preview of how it looks on a device](docs/images/compose-vice.png)

NotifyVice sends messages to Windows devices in Microsoft Intune: to every device, to Entra groups or to single devices, in one or more tenants. A message shows as a Windows notification, or as a window the user must confirm, and NotifyVice shows which devices showed it and who confirmed it.

It is a companion to [LogVice](https://github.com/Baldissera88/LogVice), [PolicyVice](https://github.com/Baldissera88/PolicyVice), [PxeVice](https://github.com/Baldissera88/PxeVice) and [TrackVice](https://github.com/Baldissera88/TrackVice): one portable exe, the same themes, and its activity log opens in LogVice.

**Download:** `NotifyVice.msi` or the portable `NotifyVice.exe` from [Releases](../../releases/latest). The files are not code signed, so SmartScreen warns on the first start. Each release has `SHA256SUMS.txt` with the hash of every file. From 3.0.0 NotifyVice updates itself, see [Updates](#updates).

**Full guide:** [docs/GUIDE.md](docs/GUIDE.md) explains every part of NotifyVice, one task at a time.

**On this page:** [What's new in 3.2](#whats-new-in-32) · [What's new in 3.1](#whats-new-in-31) · [What's new in 3.0](#whats-new-in-30) · [Versions](#versions) · [How it works](#how-it-works) · [Messages](#messages) · [Test on this PC](#test-on-this-pc) · [Brands](#brands) · [Sent messages](#sent-messages) · [Sign-in](#sign-in-and-permissions) · [Settings](#settings) · [Help and feedback](#help-and-feedback) · [Updates](#updates) · [The new layout](#the-new-layout) · [Command line](#command-line) · [Deploy, updates and policies](#deploy-updates-and-policies) · [Privacy](#privacy) · [Building](#building) · [Changelog](#changelog) · [License](#license)

## What's new in 3.2

- **Version card.** The Start page and Home show the version you have, how it was installed and whether it is up to date, with **Update**, **What's new** and **Check now**.
- **Checks every time it opens.** NotifyVice asks GitHub for a new version as soon as it opens, then every 6 hours. **Update** looks at the release again before it installs.

## What's new in 3.1

- **Add a tenant with one sign-in.** Add tenant > **Sign in with Microsoft**: pick your account, and NotifyVice finds the tenant ID, the name and the domain and adds the tenant signed in. Or type an email address or a domain and press **Find tenant**.
- **Clean up expired messages.** **Clean up expired…** on the Sent tab deletes the remediations of expired messages from Intune, and an automatic clean-up does it 7 days after a message expired (Settings > New messages, or the `CleanupDays` policy).
- **Results are kept.** Before deleting, NotifyVice saves the last results on your PC, so a deleted message stays in the Sent list with its results.

## What's new in 3.0

NotifyVice 3.0 gets the look and the shared parts of LogVice and TrackVice 3.0: six themes, Settings, Help, updates, browser sign-in, and an optional new layout. Everything you did in 0.0.2 works as before.

![The Start page with four cards and the last messages sent](docs/images/welcome-vice.png)

- **Six themes.** Light, Dark, Vice, Terminal, Amber and Synthwave, or System to follow Windows. New installs start with Vice, and an existing install keeps the look it had. A theme picker is in Settings > Appearance, and the theme button steps through them all.
- **A Start page.** Cards for **Write a message**, **Test on this PC**, **Add a tenant** or **Sign in**, and **Look around**, which adds a made-up tenant for one run. Below them are the last five messages sent.
- **Back and Forward.** Alt+Left and Alt+Right, or the mouse buttons, go back to the tab and the sent message you had open. NotifyVice also opens on the tab you used last.
- **Settings.** A window with subjects, a search box, a mark on each setting you changed and **Reset** for each subject. Settings that your organization has fixed with a policy say so and cannot be changed.
- **Help.** F1 opens a menu with Welcome, What's new, Keyboard shortcuts, Command line, Report a problem, Suggest a feature, GitHub and About.
- **Updates.** NotifyVice checks GitHub for a new version and installs it in one window that shows each step. See [Updates](#updates).
- **Browser sign-in.** Sign-in opens the browser, and is often single sign-on. Sign in with a code is still there.
- **Copy for ticket** (Ctrl+Shift+C) and **Export**. Copy what a sent message did on each device as plain text, or save it as CSV or as an HTML report.
- **A command palette.** Ctrl+K or Ctrl+P finds a page, an action, a sent message or a setting by typing.
- **An optional new layout** with a sidebar, a top bar and a Home page. The classic layout stays the default. See [The new layout](#the-new-layout).
- **Anonymous usage data**, off until you turn it on, and Report a problem and Suggest a feature, which show what goes along before you send it. See [Privacy](#privacy).
- **Policies.** An administrative template for Intune and Group Policy turns the update check and usage data off, fixes the layout and the sign-in method, and sets the sign-in app.

More in the [changelog](CHANGELOG.md).

<table>
  <tr>
    <td><img src="docs/images/sent-vice.png" alt="The Sent tab with a message and what each device reported"></td>
    <td><img src="docs/images/settings-vice.png" alt="The Settings window with subjects on the left"></td>
  </tr>
  <tr>
    <td align="center">Sent messages and what each device reported</td>
    <td align="center">Settings</td>
  </tr>
  <tr>
    <td><img src="docs/images/newlayout-vice.png" alt="The new layout with a sidebar and the Home page"></td>
    <td><img src="docs/images/palette-vice.png" alt="The command palette with a search for a message"></td>
  </tr>
  <tr>
    <td align="center">The new layout</td>
    <td align="center">The command palette</td>
  </tr>
</table>

## Versions

| Version | What it is |
|---|---|
| **3.2.0** | A version card on the Start page and Home, and an update check every time NotifyVice opens |
| 3.1.0 | Add a tenant with one sign-in, and clean-up of expired messages in Intune, with the results kept |
| 3.0.0 | The look and shared parts of LogVice and TrackVice 3.0: themes, Settings, Help, updates, browser sign-in, a command palette and an optional new layout |
| 0.0.2 | Test on this PC, and brands with a sender, an icon and a banner |
| 0.0.1 | First version: compose, send, Sent results, several tenants |

Version 3.0.0 jumps from 0.0.2 so that NotifyVice shares its major version with LogVice and TrackVice. The [changelog](CHANGELOG.md) has every version with its product code.

## How it works

Intune has no built-in way to show a message on a Windows device. NotifyVice uses remediations, which can run a script as the signed-in user:

1. Each message becomes a remediation named `NotifyVice | <title> | <time>`, published by NotifyVice, that runs as the signed-in user in 64-bit PowerShell.
2. Its detection script carries the message. It shows the notification or the window once per user, and writes one line with the result, such as `NotifyVice 3cb084cba621: Acknowledged; user=CONTOSO\anna; at=2026-11-13T10:15:00Z`.
3. NotifyVice reads those lines back from the remediation's device run states, and shows them per device.

The detection script always reports that nothing needs fixing, so the remediation script never runs.

| Send | What happens | When devices show it |
|---|---|---|
| **Now** | Runs the remediation on each device, like the **Run remediation** device action, in Graph batches of 20 | Within minutes, on devices that are on and online |
| **At next check-in** | Assigns the remediation to the groups or all devices, to run once | When devices next check in for remediations, which can take up to about 8 hours |

A message sent now to groups or all devices is also assigned to run once, so devices that are off show it when they start. Turn that off in Settings > Messages. A user sees each message once, however often it runs, and nobody sees it after **Show until**.

## Messages

| | |
|---|---|
| Severity | **Information** goes to the notification center after a few seconds. **Warning** and **Urgent** stay on screen until the user closes them, and on Windows 11 22H2 and later Urgent can also break through do not disturb |
| Show as | A **notification**, or a **window** on top of other windows with an **OK, I have read it** button. The window closes as not confirmed after the wait time, at most 50 minutes |
| Window style | **System** follows light or dark mode on the device. **Light**, **Dark** and **Vice** use the same colours as the Vice apps. The window has no title bar, can be moved by dragging, and shows the severity as a coloured bar, an icon and a label |
| Sender | Shown as the sender of the notification, such as Contoso IT. Set a default per tenant |
| Link | An optional button with an https:// link, such as a status page |
| Show until | Devices that get it later do not show it, and the notification is removed from the notification center then |

## Test on this PC

Write a message and press **Test on this PC** (Ctrl+Shift+Enter) to see it on your own PC, the way a device shows it. NotifyVice runs the same script a device runs, as you, and shows the line the device would report. No tenant or sign-in is needed, so you can try messages, severities, windows and brands before adding a tenant. A test is shown every time, and is not remembered as seen.

From the command line:

```powershell
.\NotifyVice.exe /test /title "Planned restart" /body "Save your work." /severity warning
.\NotifyVice.exe /test /window /style vice /brand "Service desk"
```

## Brands

A brand is a sender name, an icon and a banner, such as **Service desk** or **Security**. Pick one under **Branding** in Compose, and make or change them with **Manage brands**.

| | Notification | Window |
|---|---|---|
| Icon | The sender's icon, next to the sender name | Next to the sender name |
| Banner | Across the top | Across the top, above the severity |

NotifyVice crops and compresses the pictures when you choose them: the icon to 96 x 96 pixels and at most 8 KB, the banner to 728 x 360 pixels (the shape of a notification hero image) and at most 24 KB. The pictures travel inside the remediation script, so a message with both stays under Microsoft's guidance of 64 KB per script. Each device keeps a picture once in `%LOCALAPPDATA%\NotifyVice\Images`.

Brands are kept in `%LOCALAPPDATA%\NotifyVice\Brands`. Set **Brand folder** in Settings > Branding to a synced Teams or OneDrive folder, so the whole team uses the same brands.

## Sent messages

The **Sent** tab lists every message sent from NotifyVice in the tenant, also by other admins, and what each device reported:

| Result | Meaning |
|---|---|
| Shown | The notification was shown |
| Read | The user pressed OK in the window |
| Not confirmed | The window closed after the wait time |
| Shown before | The user had already seen it |
| Nobody signed in | The device ran it with no user signed in |
| Waiting | The device has not reported yet |
| Expired, Withdrawn | It was not shown |
| Failed | The script failed. The output shows why |

Results are read every 30 seconds while the tab is open, and saved on your PC. **Send again to waiting** runs it again on devices that have not reported, **Reuse** starts a new message with the same text, **Withdraw** stops devices that have not shown it yet from showing it, and **Delete** removes the remediation from Intune after saving the last results on your PC, so the message stays in the list, greyed, with its results.

**Copy for ticket** (Ctrl+Shift+C) copies the message and what each device reported as plain text, for a ticket or a mail: the selected devices, or all of them, up to 200. **Export results** saves the same as a CSV file or an HTML report, and **Export the sent list** saves the list of messages as CSV. See [Copy for ticket and export](docs/GUIDE.md#copy-for-ticket-and-export).

**Clean up expired…** lists the messages that have expired, all ticked, and **Delete from Intune** deletes their remediations. NotifyVice also cleans up by itself 7 days after a message expired: choose 3, 7, 14 or 30 days or Off in Settings > New messages, or fix it with the `CleanupDays` policy. It only deletes remediations NotifyVice made, in the tenant you are signed in to, and writes each deletion in the activity log. A deleted message stays in the list, greyed and marked **Deleted from Intune**, with the results it had, so Copy for ticket and Export still work. **Remove from this list** removes it.

If the network is lost, NotifyVice keeps the lists it last read and says "No connection - showing what was read at 10:42", with **Retry**.

## Sign-in and permissions

**Add tenant** > **Sign in with Microsoft** adds a tenant with one sign-in: pick the account, and NotifyVice reads the tenant ID, the organization name and the default domain, and keeps you signed in. You can also type an email address or a domain, such as `anna@fabrikam.com` or `fabrikam.com`, and press **Find tenant**: NotifyVice looks up the tenant ID in Microsoft's public sign-in metadata and signs in with that address. The tenant ID and client ID can still be typed under **Advanced**, where **Add without signing in** adds the tenant without a sign-in. Switch between tenants with the tenant button. NotifyVice signs in with the browser: it opens the Microsoft sign-in page, and on a PC joined to Microsoft Entra ID that is often single sign-on. If the browser cannot be used, NotifyVice changes to **Sign in with a code** by itself and says why, and you can choose the code yourself in the sign-in window. It uses the Microsoft Graph Command Line Tools app, or your own app registration per tenant. The tokens are kept in memory until NotifyVice closes, and nothing is saved.

Delegated Microsoft Graph permissions:

- `DeviceManagementConfiguration.ReadWrite.All` to create, assign, read and delete the remediations
- `DeviceManagementManagedDevices.Read.All` to list Windows devices
- `DeviceManagementManagedDevices.PrivilegedOperations.All` to run a remediation on a device
- `GroupMember.Read.All` to find groups and their members
- `User.Read` to sign in

The account also needs an Intune role that can create and assign remediations and run them, such as Intune Administrator, or a custom role with **Device configurations** and **Remote tasks: Run remediation**.

Remediations need Windows Enterprise or Education E3 or E5, Microsoft 365 F3, or Windows 365 Enterprise on the devices.

An app registration of your own needs the redirect URI `http://localhost` under **Mobile and desktop applications** for the browser sign-in, and public client flows turned on for the code. The policies `SignInMethod` and `GraphClientId` fix the method and the app for everyone.

## Settings

**Settings** (Ctrl+,) opens a window with subjects on the left and a search box on top: **Appearance**, **General**, **Messages**, **Sign-in**, **Branding**, **LogVice**, **Updates**, **Data and privacy** and **What NotifyVice needs**. A mark shows on each setting you changed, and **Reset** puts back the defaults of the subject you are on. A setting that a policy has fixed shows **Set by your organization.** and cannot be changed. Settings are kept in `HKEY_CURRENT_USER\Software\NotifyVice`.

## Help and feedback

**Help** (F1) opens a menu:

- **Welcome** shows the Start page.
- **What's new** shows the changelog with the newest version first.
- **Keyboard shortcuts** and **Command line** list the keys and the options.
- **Report a problem** and **Suggest a feature** show exactly what goes along before anything leaves, with the names of tenants, devices, groups, users and brands, your message titles, and the name of the PC, the user and the domain removed. The text goes to the clipboard only when the link cannot be opened or is too long. Then you open a GitHub issue or an e-mail yourself.
- **NotifyVice on GitHub** and **About NotifyVice**, which has the version, the permissions and the licences.

## Updates

A card at the top of the Start page and of Home shows the version you have and whether it is up to date. NotifyVice asks GitHub for its latest release as soon as it opens, and then every 6 hours while it is open. When it is newer, the card says so with **Update**, **What's new** and **Check now**, and the status bar says so with **Install**. **Update** looks at the release again before it installs. NotifyVice downloads the files from GitHub only, checks them against the release's `SHA256SUMS.txt`, and installs them in one **Updating NotifyVice** window that shows each step. It waits while a message is being sent, resent, withdrawn or deleted, and offers no pre-releases. If an update fails, the window says why and has **Retry**, **Show the log** and **Release page**.

The check does not run as SYSTEM, in Windows PE, during Windows setup or the Autopilot Enrollment Status Page, or while a task sequence runs. Turn it off under Settings > Updates, or for everyone with the policy `DisableUpdateCheck`.

NotifyVice 0.0.2 has no update check: install 3.0.0 with the MSI or replace the exe once.

## The new layout

NotifyVice 3.0 has a second layout beside the classic one. It is optional: NotifyVice starts in the classic layout, and nothing changes until you choose the new one.

![The new layout with the sidebar, the top bar and Home](docs/images/newlayout-vice.png)

- A **sidebar** with **Home**, **Compose**, **Devices**, **Sent** and **Activity**, and **Test on this PC**, **Brands** and **Tenants** under Tools. **Settings** and **Help** are at the bottom.
- A **top bar** with Back and Forward, the tenant, page and message as a breadcrumb, a search box, Refresh and the theme button.
- A **Home** page with the tenant and sign-in state, the last messages sent with how far they reached, quick actions, and devices that are still waiting.

**Turn it on:** select **Try the new UI** on the Start page, or Help > **Try the new layout**, or Settings > **Appearance** > **Layout**, or use the command palette. **Turn it off:** select **Classic layout** on Home, or use the same places. Nothing is read again when you switch. For one run only, start `NotifyVice.exe --layout new` or `--layout classic`. An administrator can fix the layout for everyone with the policy `Layout`. See the [guide](docs/GUIDE.md#the-new-layout).

## Activity log

Everything NotifyVice creates, sends, withdraws and deletes is written to `%LOCALAPPDATA%\NotifyVice\NotifyVice.log` in the CMTrace format, with who did it. A copy of each message and the devices it went to is kept in `%LOCALAPPDATA%\NotifyVice\Sent`, so the Sent tab can show devices that have not reported yet.

## Command line

```
NotifyVice.exe                 Open the window
NotifyVice.exe --demo          Open the window with a sample tenant
NotifyVice.exe /test           Show a sample message on this PC, as a device would
NotifyVice.exe /script <file>  Write the script a device runs for a sample message
  /title <text> /body <text> /severity <information|warning|urgent> /window
  /style <system|light|dark|vice> /brand <name>
NotifyVice.exe /permissions    List the Microsoft Graph permissions
```

Options for the window, for one run:

```
--theme <name>                 light, dark, vice, terminal, amber, synthwave or system
--layout <new|classic>         The new layout or the classic one
--fold                         Start the new layout with the sidebar folded
--shot <file.png>              Save a picture of the window and exit
  --size <WxH> --page <name>   Size of the picture, and the page to show
```

`--shot` with `--demo` makes the pictures for documents, and saves no settings. Test the device script on a device as a normal user before sending to many devices:

```powershell
.\NotifyVice.exe /script test.ps1 /window
powershell.exe -ExecutionPolicy Bypass -File .\test.ps1
```

## Download and install

Download `NotifyVice.exe` from [Releases](../../releases) to run it without installing, or `NotifyVice.msi` to install it for all users:

```powershell
msiexec /i NotifyVice.msi /qn
```

NotifyVice needs .NET Framework 4.5 or later, which Windows 10, Windows 11 and Windows Server 2016 and later already have. Check that a file you downloaded is what GitHub built:

```powershell
Get-FileHash .\NotifyVice.msi -Algorithm SHA256     # compare with SHA256SUMS.txt
gh attestation verify .\NotifyVice.msi -R Baldissera88/NotifyVice
```

## Deploy, updates and policies

| Setting | Value |
|---|---|
| Install command | `msiexec /i NotifyVice.msi /qn` |
| Uninstall command | `msiexec /x {A5F1203B-2ED7-48A3-A30E-373A076B4DD0} /qn` |
| Detection | MSI product code `{A5F1203B-2ED7-48A3-A30E-373A076B4DD0}` (version 3.2.0) |
| Upgrade code | `{EE9B8A6E-EA77-4DC9-AB06-16D2E6DB4A77}` (the same for every version) |

Each new version has a new product code, listed in the [changelog](CHANGELOG.md) and in the release notes. Add the new version as an app that supersedes the earlier one, or deploy the MSI over it: it upgrades in place. Users without administrator rights cannot install an update from the status bar, so on managed devices deploy new versions with Intune or ConfigMgr and turn the update check off.

Policy values, set with the administrative template in [`policy/`](policy), turn features off for everyone, fix a choice or set the sign-in app. Import `NotifyVice.admx` and `en-US/NotifyVice.adml` in Intune under **Devices > Configuration > Import ADMX**, or copy them to the Group Policy central store. The files are revision 1.1.

| Key | Value | Type | Data | What it does |
|---|---|---|---|---|
| `HKLM\SOFTWARE\Policies\NotifyVice` | `DisableUpdateCheck` | DWORD | `1` | Turns off the update check and the update note |
| `HKLM\SOFTWARE\Policies\NotifyVice` | `DisableUsageData` | DWORD | `1` | Turns off anonymous usage data, and the question about it |
| `HKLM\SOFTWARE\Policies\NotifyVice` | `Layout` | String | `Classic` or `New` | Not a switch: fixes the layout and hides the buttons that change it |
| `HKLM\SOFTWARE\Policies\NotifyVice` | `SignInMethod` | String | `Browser` or `DeviceCode` | Not a switch: fixes how users sign in |
| `HKLM\SOFTWARE\Policies\NotifyVice` | `CleanupDays` | DWORD | `0` to `365` | Not a switch: deletes NotifyVice's remediations this many days after a message expired; `0` turns the clean-up off |
| `HKLM\SOFTWARE\Policies\NotifyVice` | `GraphClientId` | String | A client ID | Not a switch: the app registration the sign-in uses for every tenant, instead of the default or the one set per tenant |

## Privacy

NotifyVice has no server of its own. In short:

- **Microsoft Graph.** Your messages, the devices and groups of your tenant, and the results go between your PC and Microsoft Graph, and nowhere else. Tokens stay in memory. **Find tenant** asks `login.microsoftonline.com` for the public sign-in metadata of the domain you typed.
- **GitHub.** The update check asks `api.github.com` for the latest release, and an update you install is downloaded from `github.com`. Nothing about you, the tenant or the messages is sent.
- **Anonymous usage data.** Off until you turn it on. Then, once a day, NotifyVice sends counts of which features were used, with the version and the Windows build. Never the text, title or link of a message, or the name of a tenant, device, group, user or brand. Settings > Data and privacy shows the exact text first.
- **Report a problem** and **Suggest a feature** show what goes along, and you send it yourself.

The full list, with where everything is kept on your PC and how to remove it, is in [PRIVACY.md](PRIVACY.md). How to report a security problem is in [SECURITY.md](SECURITY.md).

## Building

On Windows, with the C# compiler that ships with .NET Framework:

```powershell
.\build.ps1          # NotifyVice.exe
.\build.ps1 -Msi     # and NotifyVice.msi, with WiX Toolset 3
```

On Linux, with Mono and msitools: `./build.sh` builds the exe, `./package.sh` the exe and the MSI, and `./tests/run.sh` runs the tests. The GitHub workflow builds both files, runs the tests and attaches the files to a release. [docs/RELEASE.md](docs/RELEASE.md) describes how a release is made, [docs/TESTING.md](docs/TESTING.md) is a checklist for a real tenant, and the [roadmap](ROADMAP.md) says what comes next.

## Changelog

See [CHANGELOG.md](CHANGELOG.md) for every version.

## License

NotifyVice is free to use, also at work and for customers, under the [Vice Tools License](LICENSE). The source code is public so you can see what NotifyVice does, but it may not be copied, changed or shared without permission. Versions up to 0.0.2 keep the MIT license they were released with.

For other uses or questions, write to [dbal.itx@gmail.com](mailto:dbal.itx@gmail.com).

## Author

Developed by **Daniel L. Baldissera**.
