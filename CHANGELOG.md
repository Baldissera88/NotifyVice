# Changelog

All versions of NotifyVice, newest first.

### At a glance

| Version | Highlights | Upgrade |
|---|---|---|
| **3.2.0** (latest) | A version card on the Start page and Home, and an update check every time NotifyVice opens | From 3.0.0 NotifyVice updates itself; from 0.0.2, install it once with the MSI |
| 3.1.0 | Add a tenant with one sign-in, and clean-up of expired messages in Intune | |
| 3.0.0 | Six themes, Settings, Help, updates from GitHub, browser sign-in, Copy for ticket and export, a command palette and an optional new layout | 0.0.2 has no update check: install 3.0.0 with the MSI or replace the exe once. From 3.0.0 NotifyVice updates itself |
| 0.0.2 | Test on this PC, and brands with a sender, an icon and a banner | |
| 0.0.1 | First version: compose, send, Sent results, several tenants | |

## NotifyVice 3.2.0

17 December 2026.

| | |
|---|---|
| Product code | `{A5F1203B-2ED7-48A3-A30E-373A076B4DD0}` |
| Upgrade code | `{EE9B8A6E-EA77-4DC9-AB06-16D2E6DB4A77}` (unchanged) |
| Files | `NotifyVice.msi`, `NotifyVice.exe`, `SHA256SUMS.txt` |

NotifyVice 3.2.0 shows the version you have and whether it is up to date on the Start page, and checks for a new version every time it opens.

### New in 3.2.0

- **Version card.** The Start page and Home now show a version card: the version you have, how it was installed, and whether it is up to date, with **Update**, **What's new** and **Check now**.
- **Checks when it opens.** NotifyVice checks for a new version as soon as it opens, then every 6 hours. **Update** looks at the release again before it installs.
- **Check now** from Settings or the Help menu shows its answer on the card when the Start page or Home is open.

### Changed in 3.2.0

- The start page shows the version and the update state, and the check runs every time the app opens.

## NotifyVice 3.1.0

16 December 2026.

| | |
|---|---|
| Product code | `{30ACDAF6-2F37-4602-AD2E-865E53A1C7B3}` |
| Upgrade code | `{EE9B8A6E-EA77-4DC9-AB06-16D2E6DB4A77}` (unchanged) |
| Files | `NotifyVice.msi`, `NotifyVice.exe`, `SHA256SUMS.txt` |

Connecting a tenant takes one sign-in, and expired messages can be cleaned up from Intune.

### New in 3.1.0

- **Add a tenant with one sign-in.** **Sign in with Microsoft** in Add tenant opens the account picker. NotifyVice reads the tenant ID, the organization name and the default domain, and adds the tenant already signed in. The name and the sender are filled in, and you can change them.
- **Find a tenant by email address or domain.** Type `anna@fabrikam.com` or `fabrikam.com` and press **Find tenant**. NotifyVice looks up the tenant ID in Microsoft's public sign-in metadata, without signing in, and then signs in with that address filled in. A domain no tenant uses says so.
- **Already added.** A tenant that is already in the list is not added twice: NotifyVice says so and switches to it.
- **Clean up expired…** on the Sent tab lists the messages that have expired, all ticked. **Delete from Intune** deletes their remediations and says how many were deleted.
- **Automatic clean-up** in Settings > New messages: NotifyVice deletes its own remediations 3, 7, 14 or 30 days after the message expired, or never. The default is 7 days. It only deletes remediations NotifyVice made, only in the tenant you are signed in to, never while a send runs, and writes each deletion in the activity log.
- **The results are kept.** Before a remediation is deleted, NotifyVice saves the last results on your PC. A deleted message stays in the Sent list, greyed and marked **Deleted from Intune**, with its results, and Copy for ticket and Export still work. **Remove from this list** removes the copy.
- **Policy `CleanupDays`** (a DWORD from 0 to 365, 0 is off) fixes the clean-up for everyone. The administrative template in `policy/` is now revision 1.1.

### Changed in 3.1.0

- The manual fields, tenant ID or domain and client ID, are under **Advanced** in Add tenant, with **Add without signing in**, which adds the tenant from the manual fields, the name and the sender, and signs in the first time you use it. Their example text now starts with "for example", so it is not taken for a value.
- **Delete** on a message now works like the clean-up: NotifyVice reads the results a last time and keeps them on your PC, then deletes the remediation. The message stays in the Sent list, greyed and marked **Deleted from Intune**, with its results. Nothing is deleted when the results cannot be saved.
- The demo tenant has one more sent message, expired nine days ago, to try the clean-up on.

## NotifyVice 3.0.0

16 December 2026.

| | |
|---|---|
| Product code | `{750ED2D8-C1F2-407C-BD0A-CBA9932FDD80}` |
| Upgrade code | `{EE9B8A6E-EA77-4DC9-AB06-16D2E6DB4A77}` (unchanged) |
| Files | `NotifyVice.msi`, `NotifyVice.exe`, `SHA256SUMS.txt` |

NotifyVice 3.0.0 gets the look and the shared parts of LogVice and TrackVice 3.0: six themes, Settings, Help, updates, browser sign-in, and an optional new layout.

### New in 3.0.0

- **Six themes.** Light, Dark, Vice, Terminal, Amber and Synthwave, and System to follow Windows. New installs start with Vice. If you already used NotifyVice, it keeps the look you had, which is System, until you choose another. The same themes as LogVice and TrackVice.
- **Theme picker.** Settings > Appearance has a theme picker. The theme button in the header steps through all of them.
- **Themed scroll bars** on the Start page, Settings, the update window, What's new and Home. The tables keep the Windows scroll bar.
- **A new header.** **Back**, **Forward**, **Start**, **Tenant**, **Refresh**, **Theme**, **Settings** and **Help**. In a narrow window Refresh and the theme button move into a **More** menu first, and Tenant last.
- **Back and Forward.** Alt+Left and Alt+Right, the Back and Forward buttons and the mouse buttons go back to the tab and the sent message you had open, up to 30 steps. NotifyVice also opens on the tab you used last.
- **A Start page.** Cards for **Write a message**, **Test on this PC**, **Add a tenant** or **Sign in**, and **Look around**, which adds a made-up tenant, Contoso (demo), for this run only and saves nothing. The last five messages sent in the tenant are below the cards. It opens at the first start, when no tenant is added, and from **Start** or Help > **Welcome**. **Try the new UI** is at the top right.
- **A Settings window.** Subjects on the left, a search box, a mark on each setting you changed and **Reset** for each subject. It covers Appearance, General, Messages, Sign-in, Branding, LogVice, Updates, Data and privacy, and what NotifyVice needs. A setting that your organization has fixed with a policy says **Set by your organization.** and cannot be changed.
- **A Help menu** on F1: Welcome, What's new, Keyboard shortcuts, Command line, Report a problem, Suggest a feature, NotifyVice on GitHub and About NotifyVice.
- **What's new** shows this changelog in the app: headings, bullets, bold, code and links, with the newest version first.
- **Report a problem and Suggest a feature.** NotifyVice shows exactly what goes along before anything leaves. Names of tenants, devices, groups, users and brands, message titles, and the name of the PC, the user and the domain are removed. The text goes to the clipboard only when the link cannot be opened or is too long. You open the GitHub issue or the e-mail yourself.
- **Anonymous usage data.** Off until you turn it on, and NotifyVice asks once in total, on the Start page or at the third start. Then, once a day, it sends counts of which features were used, with the version and the Windows build. Never the text, title or link of a message, the names of tenants, devices, groups, users or brands, or how many devices a message reached. Settings > Data and privacy > **What is sent** shows the text first. The policy `DisableUsageData` turns it off for everyone.
- **Browser sign-in.** Sign-in opens the browser, and on a PC joined to Microsoft Entra ID that is often single sign-on. If the browser cannot be used, NotifyVice changes to the code by itself and says why, and **Sign in with a code instead** is always in the sign-in window. When Microsoft refuses a sign-in, the message names the cause, such as a missing redirect URI, a missing consent or Conditional Access. Tokens are still kept in memory only. The client ID you set per tenant is kept, and the policy `GraphClientId` overrides it.
- **Copy for ticket** (Ctrl+Shift+C). The selected sent message as plain text: version, tenant, title, severity, display, when it was sent and by whom, who it went to, how it was delivered and a summary, then one row per device, for the selected devices or for all of them, up to 200.
- **Export.** **Export results** saves what each device reported as a CSV file or as an HTML report, and **Export the sent list** saves the list of messages as CSV. The CSV is UTF-8 with a byte order mark and ISO times, and a cell that starts with `=`, `+`, `-` or `@` is made safe for Excel. The HTML report is one file with no scripts. Up to 100,000 rows.
- **No connection.** When the network drops, NotifyVice keeps the lists it last read and says "No connection - showing what was read at 10:42", with **Retry**.
- **A command palette.** Ctrl+K or Ctrl+P, in both layouts, finds a page, an action, a sent message by its title or a setting by typing, and runs it.
- **Policies.** `policy/NotifyVice.admx` and `en-US/NotifyVice.adml` (revision 1.0) have **Turn off the update check**, **Turn off usage data**, **Layout of the NotifyVice window**, **How users sign in to Microsoft Entra ID** and **Client ID for the sign-in to Intune**.
- **Pictures for documents.** `--shot <file.png>` with `--demo` saves a picture of a page of the window and exits, and saves no settings.

### New layout (optional)

- **A second layout beside the classic one.** The sidebar has **Home**, **Compose**, **Devices**, **Sent** and **Activity**, and **Test on this PC**, **Brands** and **Tenants** under Tools. **Settings**, **Help** and a button to fold the sidebar are at the bottom. A top bar has Back and Forward, the tenant, page and message as a breadcrumb, a search box, **Refresh** and the theme button. The views are the same ones as in the classic layout, so nothing is read again when you switch. **Settings** opens the Settings window.
- **Home.** Cards for the tenant and your sign-in, the last five messages sent with how far each reached, quick actions (**Write a message**, **Test on this PC**, **Look around**) and the devices that are still waiting.
- **Keys of the new layout.** Alt+1 to Alt+5 go to Home, Compose, Devices, Sent and Activity, and Alt+Home goes to Home. Ctrl+B folds the sidebar to icons, and it folds by itself in a narrow window.
- **How to switch.** Select **Try the new UI** on the Start page, or Help > **Try the new layout**, or Settings > **Appearance** > **Layout**, or the command palette. **Classic layout** on Home and the same places switch back. `--layout new` or `--layout classic` choose the layout for one run, and `--fold` starts with the sidebar folded.
- **The classic layout stays the default and is unchanged.** You only see the new layout when you choose it, and NotifyVice remembers your choice.
- **Policy.** The policy **Layout of the NotifyVice window** (`Layout`, Classic or New) fixes the layout for everyone, shows no switch and ignores `--layout`.

### Updates

- **Update check.** Eight seconds after NotifyVice starts, and then every 6 hours, it asks GitHub for the latest release. When it is newer, the status bar says so, with **Install** and **Details**. Pre-releases are not offered, and a release is offered only when its files are attached.
- **One update window.** **Updating NotifyVice** shows five steps with a moving bar in the colours of the theme. Windows asks for administrator rights once. NotifyVice opens again, and in the sample tenant only if you were in it.
- **A failed update says why.** The window shows the error and where the installer log is, and has **Retry**, **Show the log** and **Release page**.
- **A version that did not change.** When an update was started but NotifyVice is still the old version, it says so at the next start, with the likely cause.
- **Safer downloads.** The files go to `%LOCALAPPDATA%\NotifyVice\Updates` and are checked against `SHA256SUMS.txt`, and again, locked, just before the installer runs. NotifyVice only downloads from GitHub's own hosts.
- **Waits when it must.** An update is not installed while a message is being sent, sent again, withdrawn or deleted: "NotifyVice installs the update when the send has finished." There is no check, and no install, when NotifyVice runs as SYSTEM, in Windows PE, during Windows setup or the Autopilot Enrollment Status Page, while a task sequence runs, or with `--shot`. The policy `DisableUpdateCheck` turns the check off for everyone.
- **0.0.2 cannot update itself.** Install 3.0.0 with the MSI or replace the exe once. From 3.0.0 NotifyVice updates itself.

### Changed in 3.0.0

- NotifyVice is now under the Vice Tools License: free to use, also at work and for customers. The source code is public so you can see what NotifyVice does, but it may not be copied, changed or shared without permission. Versions up to 0.0.2 keep the MIT License they were released with.
- Sign-in opens the browser by default. Sign in with a code is still there.
- About is now under Help (F1).
- Version 3.0.0 jumps from 0.0.2 so that NotifyVice shares its major version with LogVice and TrackVice.

### Upgrade

0.0.2 has no update check: install 3.0.0 with the MSI or replace the exe once. From 3.0.0 NotifyVice updates itself. The MSI replaces 0.0.2 in place with no uninstall. Your settings, tenants, brands and the activity log stay where they are.

### Not in 3.0.0

The log viewer features of LogVice and the customer features of TrackVice are not part of NotifyVice. What comes next is in the [roadmap](ROADMAP.md).

## NotifyVice 0.0.2

16 November 2026.

| | |
|---|---|
| Product code | `{B4F7E214-6800-4FA9-AA42-DB8961D3CA37}` |
| Upgrade code | `{EE9B8A6E-EA77-4DC9-AB06-16D2E6DB4A77}` (unchanged) |
| Files | `NotifyVice.msi`, `NotifyVice.exe` |

- **Test on this PC**: shows the message on your own PC exactly as a device shows it, and reports what the device would report. It needs no tenant and no sign-in, and is shown every time, so you can test again and again. Also `NotifyVice.exe /test` on the command line
- **Brands**: a sender name, an icon and a banner the team picks for each message, such as Service desk or Security. Manage them with Manage brands in Compose
- The icon is shown as the sender's icon in the notification and next to the sender in the window. The banner is shown across the top of both
- Pictures are cropped and compressed when they are chosen (icon 96 x 96 PNG up to 8 KB, banner 728 x 360 JPEG up to 24 KB), so a message stays under Microsoft's 64 KB guidance for a remediation script. Devices keep each picture once in `%LOCALAPPDATA%\NotifyVice\Images`
- **Brand folder** in Settings: point it at a synced Teams or OneDrive folder so the whole team shares the same brands
- Command line: `/brand <name>` uses a brand with `/test` or `/script`

## NotifyVice 0.0.1

13 November 2026. First version.

| | |
|---|---|
| Product code | `{BA572A5E-14A4-4DB6-9692-7BE522826804}` |
| Upgrade code | `{EE9B8A6E-EA77-4DC9-AB06-16D2E6DB4A77}` |
| Files | `NotifyVice.msi`, `NotifyVice.exe` |

- **Compose**: title, text, severity (Information, Warning, Urgent), sender, an optional link and how long the message is shown, with a live preview
- Shown as a **Windows notification**, or as a **window the user must confirm**, so you can see who read it. The window comes in the Vice app styles: System (follows light or dark mode on the device), Light, Dark and Vice
- **Send to** all Windows devices, Entra groups of devices or users, or devices selected on the Devices tab
- **Now** runs it on each device like Run remediation, through Graph batches. **At next check-in** assigns it to run once. Messages sent now to groups or all devices are also assigned, so devices that are off show it later
- Each message is a remediation in Intune that runs as the signed-in user, shows the message once per user and reports the result
- **Sent** tab with every message sent from NotifyVice in the tenant, and per device: shown, confirmed, not confirmed, nobody signed in, failed or waiting. Read every 30 seconds while the tab is open
- Send again to devices that are waiting, reuse a message, withdraw it or delete it from Intune
- **Several tenants**, each with its own device code sign-in, sender and optional client ID. Tokens are kept in memory only
- **Activity** tab, and an activity log in the CMTrace format in `%LOCALAPPDATA%\NotifyVice`, which opens in LogVice
- Command line: `/script` writes the device script for a sample message, to review or test it on a device
- Light, Dark and Vice themes, the same as LogVice and PolicyVice

## Install and upgrade

NotifyVice needs Windows 10, Windows 11 or Windows Server 2016 or later. It runs on the .NET Framework that comes with Windows (4.5 or later).

| Package | How to upgrade from an earlier version |
| --- | --- |
| NotifyVice.msi | Run the 3.2.0 MSI. It replaces an earlier NotifyVice in place, with no uninstall needed |
| NotifyVice.exe (portable) | Replace the exe. Your settings stay in the registry of your account |

| MSI setting | Value |
| --- | --- |
| Install command | `msiexec /i NotifyVice.msi /qn` |
| Uninstall command | `msiexec /x {A5F1203B-2ED7-48A3-A30E-373A076B4DD0} /qn` |
| Product code (3.2.0) | `{A5F1203B-2ED7-48A3-A30E-373A076B4DD0}` |
| Product code (3.1.0) | `{30ACDAF6-2F37-4602-AD2E-865E53A1C7B3}` |
| Product code (3.0.0) | `{750ED2D8-C1F2-407C-BD0A-CBA9932FDD80}` |
| Product code (0.0.2) | `{B4F7E214-6800-4FA9-AA42-DB8961D3CA37}` |
| Product code (0.0.1) | `{BA572A5E-14A4-4DB6-9692-7BE522826804}` |
| Upgrade code (all versions) | `{EE9B8A6E-EA77-4DC9-AB06-16D2E6DB4A77}` |
| Publisher | Daniel L. Baldissera |
| Install context | System, per machine |
| Restart | Not needed |

In Intune or ConfigMgr, add 3.2.0 as a new app that supersedes the earlier version and detects the new product code. Devices then upgrade without an uninstall step.

## Known limitations

- The exe and MSI are unsigned. SmartScreen warns on downloaded copies, and AppLocker or WDAC need them signed with your own certificate.
- A message is a remediation, so devices need a license that includes remediations (Windows Enterprise or Education E3 or E5, Microsoft 365 F3, or Windows 365 Enterprise).
- A message sent now reaches only devices that are on and online. Devices that are off show it later only when it is also assigned to run once.
- The window of a message has the four styles System, Light, Dark and Vice. More are on the [roadmap](ROADMAP.md).
