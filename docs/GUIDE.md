# NotifyVice guide

This guide explains NotifyVice one task at a time. It is written for an Intune admin who has not used NotifyVice before. For a quick start, see the [README](../README.md).

All tenants, devices and names in the pictures are made up.

**Contents**

- [Quick start](#quick-start)
- [Compose](#compose)
- [Test on this PC](#test-on-this-pc)
- [Brands](#brands)
- [Sending](#sending)
- [Sent and results](#sent-and-results)
- [Copy for ticket and export](#copy-for-ticket-and-export)
- [Tenants and sign-in](#tenants-and-sign-in)
- [Settings](#settings)
- [Help](#help)
- [Updates](#updates)
- [The new layout](#the-new-layout)
- [Command palette](#command-palette)
- [Keyboard shortcuts](#keyboard-shortcuts)
- [Command line](#command-line)
- [Policies](#policies)
- [Troubleshooting](#troubleshooting)
- [Privacy](#privacy)

## Quick start

1. **Start NotifyVice.** The first time, the Start page opens with four cards. It also opens from **Start** in the header and from Help > **Welcome**.

   ![The Start page](images/welcome-vice.png)

2. **Write a message.** Select **Write a message**, type a title and a text, and pick a severity. The preview shows how a device shows it.
3. **Test it on your own PC.** Press **Test on this PC** (Ctrl+Shift+Enter). No tenant is needed.
4. **Look around.** No tenant at hand? Select **Look around** on the Start page. It adds a made-up tenant, Contoso (demo), for this run only, with devices and sent messages to click on. Nothing is saved.
5. **Add your tenant.** Select **Add a tenant**, enter the tenant ID or a domain, and sign in. Then choose who gets the message, and press **Send** (Ctrl+Enter).
6. **See the results.** The **Sent** tab shows which devices showed the message and who confirmed it.

## Compose

![Compose with a live preview](images/compose-vice.png)

| Part | What it does |
|---|---|
| Title and text | What the user reads. The preview on the right changes as you type |
| Severity | **Information** goes to the notification center after a few seconds. **Warning** and **Urgent** stay on screen until the user closes them. On Windows 11 22H2 and later, Urgent can also break through do not disturb |
| Show as | A **notification**, or a **window** that must be confirmed with **OK, I have read it**. The window closes as not confirmed after **Wait for the button**, at most 50 minutes |
| Window style | System (follows light or dark mode on the device), Light, Dark or Vice |
| Sender | Shown as the sender of the notification, such as Contoso IT. Set a default per tenant |
| Link | An optional button with an https:// link |
| Branding | A sender, an icon and a banner. See [Brands](#brands) |
| Show until | Devices that get the message later do not show it, and it is removed from the notification center then. The default is in Settings > Messages |
| Devices | **All Windows devices** in Intune, **Entra groups** of devices or users, or the **devices selected** on the Devices tab |
| When | **Now**, or **At next check-in** |

**New message** starts again with an empty message. **Reuse** on a sent message fills Compose with its text.

## Test on this PC

**Test on this PC** (Ctrl+Shift+Enter) runs the same script a device runs, on your own PC, as you. It shows the notification or the window the way a device shows it, and the status bar shows the line the device would report. No tenant or sign-in is needed. A test is shown every time and is not remembered as seen, so you can test again and again.

Use it to try severities, window styles and brands, and to read the result line before you send to many devices. The same from the command line is in [Command line](#command-line).

## Brands

A brand is a sender name, an icon and a banner, such as **Service desk** or **Security**.

- **Pick a brand** under **Branding** in Compose. **No branding** sends the message with the sender of the tenant.
- **Manage brands** makes, changes and removes brands. NotifyVice crops and compresses the pictures when you choose them: the icon to 96 x 96 pixels and at most 8 KB, the banner to 728 x 360 pixels and at most 24 KB.
- **Where they are kept.** In `%LOCALAPPDATA%\NotifyVice\Brands`, or in the **Brand folder** you set in Settings > Branding. Point the brand folder at a synced Teams or OneDrive folder so the whole team uses the same brands.
- **On the device.** The pictures travel inside the remediation script, which Microsoft advises to keep under 64 KB. A device keeps each picture once in `%LOCALAPPDATA%\NotifyVice\Images`.

## Sending

NotifyVice makes each message a remediation in Intune. Before it sends, a confirm page names the devices, the delivery and the remediation.

| Send | What happens | When devices show it |
|---|---|---|
| **Now** | Runs the remediation on each device, like **Run remediation**, in Graph batches of 20 | Within minutes, on devices that are on and online |
| **At next check-in** | Assigns the remediation to the groups or all devices, to run once | When devices next check in, up to about 8 hours |

A message sent now to groups or all devices is also assigned to run once, so devices that are off show it when they start. Turn that off under **Also reach devices that are off** in Settings > Messages. To send to a few devices, select them on the **Devices** tab and press **Send to selected**.

A user sees each message once, however often it runs, and nobody sees it after **Show until**.

## Sent and results

![The Sent tab](images/sent-vice.png)

The **Sent** tab lists every message sent from NotifyVice in the tenant, also by other admins. Select a message to see what each device reported. Results are read every 30 seconds while the tab is open, and **Read results** reads them now.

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

- **Send again to waiting** runs it again on devices that have not reported. Users who saw it do not see it again.
- **Reuse** starts a new message with the same text.
- **Withdraw** stops devices that have not shown it yet from showing it, and removes the notification where it is still in the notification center.
- **Delete** removes the remediation from Intune. NotifyVice first reads the results a last time and keeps them on your PC, and the message stays in the list, greyed, with its results.

**Clean up expired messages.** **Clean up expired…** above the list shows the messages that have expired, all ticked. **Delete from Intune** reads their results one last time, saves them on your PC and deletes the remediations. NotifyVice also does this by itself: Settings > New messages > **Clean up expired messages** deletes NotifyVice's remediations 3, 7, 14 or 30 days after the message expired, or never (Off). The default is 7 days, and the policy `CleanupDays` can fix it. The automatic clean-up only deletes remediations NotifyVice made, only in the tenant you are signed in to, never while a send runs and never in the demo tenant, and writes each deletion in the activity log.

**Deleted messages.** A message deleted from Intune stays in the list from the copy on your PC: greyed, with **Deleted from Intune** in the Results column and the results it had. Copy for ticket and Export work as before. **Remove from this list** removes the copy from your PC.

**No connection.** If the network is lost while NotifyVice reads, it keeps the lists it last read and shows "No connection - showing what was read at 10:42" with **Retry**. It reads again when the network is back.

## Copy for ticket and export

**Copy for ticket** (Ctrl+Shift+C) copies the selected sent message as plain text, for a ticket or a mail. It starts with the version, the tenant, the title, the severity, how it is shown, when it was sent and by whom, who it went to, how it was delivered and a summary. Then comes one row per device: the devices you selected in the results, or all of them, up to 200. If there are more, it says how many were not copied. A legend of the results ends the text.

**Export** is in the Sent tab:

| Command | What it saves |
|---|---|
| **Export results** > CSV | One row per device for the selected message. UTF-8 with a byte order mark, so Excel reads it, and ISO times. A cell that starts with `=`, `+`, `-` or `@` gets a `'` in front, so Excel does not run it as a formula |
| **Export results** > HTML | One file with a coloured edge per result. It has no scripts and every text is encoded, so it is safe to mail |
| **Export the sent list** | The list of messages as CSV |

An export holds at most 100,000 rows. The suggested file name is `NotifyVice-<title>-<date>.csv` or `.html`.

## Tenants and sign-in

**Add a tenant.** Choose **Add tenant** on the Start page, in the purple bar, in the tenant menu (Ctrl+T) or under Tenants:

- **Sign in with Microsoft** opens the account picker. Pick the account of the tenant. NotifyVice reads the tenant ID, the organization name and the default domain, fills in the name and the sender, and adds the tenant signed in. Change the name or the sender if you like, and select **Add tenant**.
- Or type an **email address or domain**, such as `anna@fabrikam.com` or `fabrikam.com`, and select **Find tenant**. NotifyVice looks up the tenant ID in Microsoft's public sign-in metadata, without signing in, and then opens the sign-in with that address filled in. This helps when the browser would otherwise pick another account.
- **Advanced** has the manual fields: a tenant ID or domain, and a client ID, with a name and a sender. **Add without signing in** adds the tenant from them; NotifyVice signs in the first time you use it.

A tenant that is already in the list is not added twice: NotifyVice says so and switches to it. Switch between tenants with the tenant button. Each tenant has its own sender and an optional client ID, which you change under Tenants > **Change**.

**Browser sign-in.** NotifyVice opens the Microsoft sign-in page in your browser. On a PC joined to Microsoft Entra ID, with Microsoft Edge, this is often single sign-on. The browser comes back to your PC on `http://localhost`, and NotifyVice waits up to 3 minutes.

**Sign in with a code.** NotifyVice shows a code, and you type it on a web page. NotifyVice changes to the code by itself when the browser cannot be started or Microsoft says the redirect URI is missing, and it says why. **Sign in with a code instead** and **Use the browser instead** in the sign-in window switch by hand. The policy `SignInMethod` fixes the method.

**Your own app.** NotifyVice uses the Microsoft Graph Command Line Tools app by default. To use an app registration of your own, put its client ID in the tenant, or set the policy `GraphClientId` for every tenant. The app needs the permissions below, the redirect URI `http://localhost` under **Mobile and desktop applications**, and public client flows turned on. A policy client ID wins over the one set in a tenant, and then the tenant box says **Set by your organization.**

**Permissions** (delegated, Microsoft Graph):

| Permission | What it is for |
|---|---|
| `DeviceManagementConfiguration.ReadWrite.All` | Create, assign, read and delete the remediations |
| `DeviceManagementManagedDevices.Read.All` | List Windows devices |
| `DeviceManagementManagedDevices.PrivilegedOperations.All` | Run a remediation on a device |
| `GroupMember.Read.All` | Find groups and their members |
| `User.Read` | Sign in |

The account also needs an Intune role that can create and assign remediations and run them, such as Intune Administrator, or a custom role with **Device configurations** and **Remote tasks: Run remediation**. Remediations need Windows Enterprise or Education E3 or E5, Microsoft 365 F3, or Windows 365 Enterprise on the devices. `NotifyVice.exe /permissions` lists the permissions.

Tokens are kept in memory until NotifyVice closes. Nothing is saved.

## Settings

![Settings](images/settings-vice.png)

**Settings** (Ctrl+,) opens a window. Subjects are on the left and a search box is on top, so `dark`, `expiry` or `client id` finds the setting.

| Subject | What is in it |
|---|---|
| Appearance | The theme, the layout (Classic or New) and whether the sidebar is folded |
| General | Whether the Start page opens at the start |
| Messages | How long a new message is shown by default, and **Also reach devices that are off** |
| Sign-in | The sign-in method, your tenants, and the client ID policy |
| Branding | The brand folder |
| LogVice | Where LogVice is, for **Open the activity log in LogVice** |
| Updates | The update check, the version, **Check now** and **What's new** |
| Data and privacy | Anonymous usage data and **What is sent**, where settings and the activity log are kept, and the policies in force |
| What NotifyVice needs | The permissions, the Intune role and the licences |

A mark shows on each setting you changed, and **Reset** puts back the defaults of the subject you are on. A setting that a policy has fixed shows **Set by your organization.** and cannot be changed. Settings are kept in `HKEY_CURRENT_USER\Software\NotifyVice`.

**Themes.** Light, Dark, Vice, Terminal, Amber and Synthwave, or System to follow the Windows app mode. New installs start with Vice, and an existing install keeps the look it had. The picker is in Settings > Appearance. The theme button in the header steps through all of them.

## Help

**Help** (F1) opens a menu:

| Item | What it does |
|---|---|
| Welcome | The Start page |
| What's new | The changelog, newest version first, with headings, bullets and links |
| Keyboard shortcuts | The keys of the layout you use |
| Command line | The options of NotifyVice.exe |
| Report a problem | Shows the text of a report, then opens a GitHub issue or an e-mail. It copies the text only when the link cannot be opened or is too long |
| Suggest a feature | The same, for a wish |
| NotifyVice on GitHub | Opens the repository |
| Try the new layout / Classic layout | Switches the [layout](#the-new-layout) |
| About NotifyVice | Version, how it works, the permissions and the licences, with **Copy details** |

**Report a problem and Suggest a feature** show exactly what goes along before anything leaves. For a problem that is the NotifyVice and Windows versions, whether you were in a tenant, the demo or none, and the last errors NotifyVice showed in this session. Names of tenants, devices, groups, users and brands, message titles, tenant and group IDs, e-mail addresses, links, and the name of the PC, the user and the domain are removed. The text is copied to the clipboard only when the link cannot be opened or is too long for it. You send it yourself.

## Updates

The card at the top of the Start page (and of Home in the new layout) shows the version you have, how it was installed, and whether it is up to date. NotifyVice asks GitHub (`api.github.com`) for its latest release as soon as it opens, and then every 6 hours while it stays open. When a newer one is out, the card says "3.2.0 is ready" with **Update**, **What's new** and **Check now**, and the status bar says so with **Install** and **Details**. **Update** looks at the release again before it installs, so a release whose files were added after it was published still installs. When GitHub cannot be reached, the card says so with **Check again**. With the policy `DisableUpdateCheck` it says "Updates are managed by your organization". Pre-releases are not offered, and a release is offered only when its files are attached.

1. Select **Install** in the status bar, or in Settings > Updates. A window shows the version you have, the new one and the release notes. Select **Install** again.
2. NotifyVice downloads `SHA256SUMS.txt` and the MSI (or the exe, for a copy run from a folder) from that release on `github.com`, to a new folder under `%LOCALAPPDATA%\NotifyVice\Updates`. It follows redirects only to GitHub's own hosts.
3. It installs the file only if its SHA-256 checksum matches, and checks the file again, locked, just before the installer runs.

**The update window.** **Updating NotifyVice** shows five steps with a bar in the colours of the theme. Windows asks for administrator rights once. NotifyVice opens again, in the sample tenant only if you were in it.

**If the update fails.** The window shows what went wrong and where the installer log is (`install.log` in the update folder). Choose **Retry**, **Show the log**, **Release page** or **Close**.

**A version that did not change.** When an update was started but NotifyVice is still the old version, it says so at the next start with the likely cause: a release that holds the files of an older version.

**It waits.** An update is not installed while a message is being sent, sent again, withdrawn or deleted: "NotifyVice installs the update when the send has finished." There is no check, and no install, when NotifyVice runs as SYSTEM, in Windows PE, during Windows setup or the Autopilot Enrollment Status Page, while a task sequence runs, or with `--shot`.

**Settings > Updates** turns the check on or off and has **Check now**; the card shows the answer when the Start page or Home is open. The policy `DisableUpdateCheck` turns the check off for everyone. Both calls use the Windows proxy settings.

NotifyVice 0.0.2 has no update check: install 3.0.0 with the MSI or replace the exe once.

**Deploy with Intune or ConfigMgr.** The MSI installs per machine, needs no restart and upgrades any earlier version in place. Add each new version as an app that supersedes the earlier one, with the product code from the [changelog](../CHANGELOG.md) as the detection rule. Users without administrator rights cannot install an update from the status bar, so turn the update check off with the policy `DisableUpdateCheck` and deploy new versions yourself.

## The new layout

NotifyVice has a second layout beside the classic one. It is optional: the classic layout is the default, and nothing changes until you choose the new one.

![The new layout](images/newlayout-vice.png)

| Part | What it has |
|---|---|
| Sidebar | **Home**, **Compose**, **Devices**, **Sent** and **Activity**. Under Tools: **Test on this PC**, **Brands** and **Tenants**. At the bottom: **Settings**, **Help** and a button to fold the sidebar to icons |
| Top bar | Back and Forward, the tenant, page and message as a breadcrumb, a search box, **Refresh** and the theme button |
| Home | Cards for the tenant and your sign-in, **Last sent** (the five newest, with how far each reached), **Quick actions** (Write a message, Test on this PC, Look around) and **Waiting devices** |

The views are the same ones as in the classic layout, so nothing is read again when you switch. **Settings** opens the Settings window.

**Turn it on:** select **Try the new UI** on the Start page, or Help > **Try the new layout**, or Settings > **Appearance** > **Layout**, or the [command palette](#command-palette). **Turn it off:** select **Classic layout** on Home, or use the same places. NotifyVice remembers your choice. `--layout new` or `--layout classic` choose the layout for one run, and `--fold` starts with the sidebar folded. The sidebar also folds by itself in a narrow window.

The policy `Layout` fixes the layout for everyone, shows no switch and ignores `--layout`.

## Command palette

**Ctrl+K** or **Ctrl+P**, in both layouts, opens a search box over the window.

![The command palette](images/palette-vice.png)

Type to find, then press Enter:

- **Places**: Start, Compose, Devices, Sent and Activity.
- **Actions**: New message, Send, Test on this PC, Refresh, Sign in, Sign out, switch tenant, Manage tenants, Manage brands, Copy for ticket, Export, What's new, Report a problem, the layout, and each theme.
- **Sent messages** by title.
- **Settings** by name or keyword.

The keys of a command are shown next to it.

## Keyboard shortcuts

| Key | What it does |
|---|---|
| F1 | Open the Help menu |
| F5 | Read devices and sent messages again |
| Ctrl+Enter | Send |
| Ctrl+Shift+Enter | Test on this PC |
| Ctrl+Shift+C | Copy for ticket |
| Ctrl+T | The tenant menu |
| Ctrl+, | Settings |
| Ctrl+F | Search the devices |
| Ctrl+K or Ctrl+P | The command palette |
| Alt+Left, Alt+Right | Back and Forward (also the mouse buttons) |
| Alt+Home | The start page, or Home in the new layout |
| Alt+1 to Alt+5 | In the new layout: Home, Compose, Devices, Sent, Activity |
| Ctrl+B | In the new layout: fold the sidebar |
| Esc | Clear the search box |

Help > **Keyboard shortcuts** shows the keys of the layout you use.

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

| Option | What it does |
|---|---|
| `--theme <name>` | light, dark, vice, terminal, amber, synthwave or system |
| `--layout new` or `--layout classic` | The layout, ignored when the policy `Layout` is set |
| `--fold` | Start the new layout with the sidebar folded |
| `--shot <file.png>` | Save a picture of the window and exit. It saves no settings and makes no update check |
| `--size <WxH>` | The size of the picture |
| `--page <name>` | The page to show: welcome, compose, devices, sent, activity, settings, about, shortcuts, commandline, whatsnew, palette or home |
| `--update <state>` | The state of the version card in a picture, with no check: uptodate, available, noinstall, checking, failed, off or managed |

Use `--shot` with `--demo`. Help > **Command line** shows the same list.

Test the device script on a device as a normal user before you send to many devices:

```powershell
.\NotifyVice.exe /script test.ps1 /window
powershell.exe -ExecutionPolicy Bypass -File .\test.ps1
```

## Policies

Import `policy/NotifyVice.admx` and `policy/en-US/NotifyVice.adml` in Intune under **Devices > Configuration > Import ADMX**, or copy them to the Group Policy central store. They are revision 1.1, with the category **NotifyVice**. All values are under `HKLM\SOFTWARE\Policies\NotifyVice`.

| Policy | Value | Type | Data |
|---|---|---|---|
| Turn off the update check | `DisableUpdateCheck` | DWORD | `1` |
| Turn off usage data | `DisableUsageData` | DWORD | `1` |
| Layout of the NotifyVice window | `Layout` | String | `Classic` or `New` |
| How users sign in to Microsoft Entra ID | `SignInMethod` | String | `Browser` or `DeviceCode` |
| Clean up expired messages | `CleanupDays` | DWORD | `0` to `365` days after a message expired; `0` is off |
| Client ID for the sign-in to Intune | `GraphClientId` | String | A client ID such as `00000000-0000-0000-0000-000000000000` |

A setting that a policy fixes shows **Set by your organization.** in Settings and cannot be changed. `GraphClientId` must be a GUID; anything else is ignored. Settings > Data and privacy lists the policies in force on the PC.

## Troubleshooting

| Problem | What to do |
|---|---|
| Sign-in says AADSTS50011 (the redirect URI does not match) | Your app registration lacks the redirect URI `http://localhost` under **Mobile and desktop applications**. Add it, or sign in with a code, or use the default app |
| Sign-in says it needs consent, or AADSTS65001, 65002 or 90094 | An administrator has to approve the permissions. Have a Global Administrator grant admin consent for Microsoft Graph Command Line Tools (or your app) with the permissions above |
| Sign-in is blocked by Conditional Access (AADSTS53003 or 530003) | A policy of your organization blocks the sign-in from this PC or app. Ask the Entra administrators, or sign in from a compliant PC. The message names the cause |
| AADSTS700016 (application not found) | The client ID is wrong, or the app is not in this tenant. Check the client ID of the tenant and the policy `GraphClientId` |
| The browser does not open, or sign-in times out after 3 minutes | NotifyVice changes to the code and says why. Use **Sign in with a code instead**. Choose Code with the policy `SignInMethod` on PCs that have no browser |
| A device stays on Waiting | The device may be off, offline, or without a signed-in user, or it has not checked in for remediations. Messages sent **Now** reach devices that are on within minutes. **At next check-in** can take about 8 hours. Use **Send again to waiting** |
| A message is not shown on the device | Check that it has not passed **Show until**, that the user has not seen it before, and that the user has not turned on do not disturb or focus. Run `NotifyVice.exe /script` on the device as the user to see the line it reports |
| Failed on a device | Select the message and read the output in the results. The script runs in 64-bit PowerShell as the user. A restricted PowerShell language mode or a blocked script policy stops it |
| Intune says remediations are not available, or a device does not run them | The device needs Windows Enterprise or Education E3 or E5, Microsoft 365 F3, or Windows 365 Enterprise. Check the license of the user and the device |
| Sending says you may not create or run remediations | Your Intune role needs **Device configurations** and **Remote tasks: Run remediation**, or the Intune Administrator role |
| The icon or banner does not show on the device | The picture is kept once per device in `%LOCALAPPDATA%\NotifyVice\Images`. Test the brand on your own PC first |
| The update does not install | Users without administrator rights cannot install the MSI. Deploy the new version with Intune or ConfigMgr and turn the update check off |
| SmartScreen warns on the first start | The exe and MSI are unsigned. Select **More info** and **Run anyway**. Check the download with `SHA256SUMS.txt` first. AppLocker and WDAC need the files signed with your own certificate |
| Settings says usage data is turned off by your organization | The policy `DisableUsageData` is set |
| The layout cannot be changed | The policy `Layout` is set |

## Privacy

NotifyVice sends your messages to your own Intune tenant through Microsoft Graph, checks GitHub for updates, and keeps its files on your PC. Anonymous usage data is off until you turn it on, and never holds the text, title or link of a message or the name of a tenant, device, group, user or brand. Report a problem and Suggest a feature show the text before anything leaves. The full list is in [PRIVACY.md](../PRIVACY.md), and how to report a vulnerability is in [SECURITY.md](../SECURITY.md).

| What | When | Where to | Turn it off |
|---|---|---|---|
| Messages, devices, groups and results | After you sign in | `graph.microsoft.com`, your tenant | Do not sign in |
| Update check | At start and every 6 hours | `api.github.com`. An update you install comes from `github.com` | Settings > Updates, or the policy `DisableUpdateCheck` |
| Anonymous usage data | Once a day, only after you turned it on | The author, over HTTPS | Settings > Data and privacy, or the policy `DisableUsageData` |
| Report a problem, Suggest a feature | Only when you send it | GitHub, or an e-mail to the author | Do not send. A page shows the text first |
