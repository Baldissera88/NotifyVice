# Testing NotifyVice on a real tenant

A checklist for NotifyVice 3.0.0 against a real Intune tenant. Test in a tenant with a few pilot devices first, and note anything that does not match.

## Before you start

1. An Intune administrator account, or a custom role that can create and assign remediations (Device configurations) and run them (Remote tasks: Run remediation).
2. Two or three Windows devices with Windows Enterprise E3 or E5 (or another license that includes remediations), Entra joined or hybrid joined, with a user signed in.
3. Add the tenant in NotifyVice and sign in. Approve the permissions when asked, or have a Global Administrator grant admin consent for Microsoft Graph Command Line Tools.
4. A second Windows PC with an older NotifyVice (0.0.2) installed with the MSI, for the upgrade check in section 12.

## 1. The device script on its own

- [ ] Compose, write a message and press Test on this PC: the notification shows, and the status bar shows the line the device would report
- [ ] Test again: it shows again (a test is not remembered as seen)
- [ ] Make a brand with an icon and a banner, pick it, and test both a notification and a window. Check the icon next to the sender, the banner on top, and that `%LOCALAPPDATA%\NotifyVice\Images` has one file per picture

- [ ] `NotifyVice.exe /script test.ps1` and then, as a normal user on a device: `powershell.exe -ExecutionPolicy Bypass -File test.ps1`
- [ ] A notification from "IT" shows, and the script writes `NotifyVice <id>: Shown; user=...`
- [ ] Run it again: it writes `AlreadyShown` and shows nothing
- [ ] `/script test.ps1 /window` shows the window. Press the button: `Acknowledged`
- [ ] `/style light`, `/style dark`, `/style vice` and `/style system` with Windows in dark mode: colours, icon, drag to move, the text scrolls when it is long
- [ ] `/severity urgent` stays on screen. On Windows 11 22H2 and later, check whether it breaks through do not disturb

## 2. One device, now

- [ ] Devices tab: the Windows devices of the tenant are listed, with user and last check-in
- [ ] Select one device, Send to selected, write a message and send it
- [ ] The confirm page names the device and the remediation
- [ ] The remediation shows in Intune > Devices > Scripts and remediations, published by NotifyVice, running as the user
- [ ] The message shows on the device within a few minutes
- [ ] The Sent tab shows the device as Shown with the user and time, within a few minutes of that

## 3. A window that must be confirmed

- [ ] Send a window to a device, and press the button on the device: the Sent tab shows Read
- [ ] Send again and leave it: after the wait time it closes, and the Sent tab shows Not confirmed

## 4. Groups and all devices

- [ ] Send to a device group: the devices in the group get it now
- [ ] Send to a user group: the Windows devices of those users get it
- [ ] The remediation is assigned to the group to run once (when Also reach devices that are off is on)
- [ ] A device that was off shows it when it starts and checks in, if the message has not expired
- [ ] Send at next check-in: nothing is pushed, the assignment is made, and devices report within about 8 hours

## 5. Sent messages

- [ ] Clean up expired… lists only expired messages; Delete from Intune deletes them in Intune and they stay greyed in the list with their results
- [ ] Automatic clean-up: with Settings > New messages > Clean up expired messages at 3 days, an expired message older than that is deleted after the next read of Sent, with a line in the activity log
- [ ] Copy for ticket and Export on a deleted message; Remove from this list

- [ ] Send again to waiting runs it on devices that have not reported. Users who saw it do not see it again
- [ ] Withdraw: a device that had not shown it reports Withdrawn, and the notification is removed from the notification center where it was still there
- [ ] Delete removes the remediation from Intune
- [ ] A message sent by another admin from NotifyVice shows in the list, with title, target and who sent it

## 6. Several tenants

- [ ] Add a second tenant, switch with the tenant button, sign in. Each tenant shows its own devices and sent messages
- [ ] Sign out of one tenant: the other stays signed in

## 7. Sign-in

- [ ] Add tenant > Sign in with Microsoft: pick an account, and the tenant is added with the right tenant ID, organization name and domain, and signed in
- [ ] Add tenant > Find tenant with an email address, and with a domain no tenant uses ("No Microsoft 365 tenant uses that domain.")
- [ ] Add the same tenant again: it says it is already in the list and switches to it
- [ ] Advanced: add a tenant by its tenant ID by hand

- [ ] Sign in to a tenant: the browser opens the Microsoft sign-in page and NotifyVice comes back signed in. On a PC joined to Entra ID, with Edge, check whether it is single sign-on
- [ ] Close the browser tab without signing in: after 3 minutes NotifyVice says it stopped, and nothing is signed in
- [ ] **Sign in with a code instead**: the code shows, the page accepts it, and NotifyVice is signed in
- [ ] With an app registration of your own that has no `http://localhost` redirect URI: NotifyVice changes to the code by itself and says why, and AADSTS50011 is named in the text
- [ ] A user without consent: the message names the missing consent. A Conditional Access block names Conditional Access
- [ ] The policy `SignInMethod` = `DeviceCode` hides the browser option. `Browser` still falls back to the code when the browser cannot start
- [ ] The policy `GraphClientId` set: the tenant's client ID box is disabled and says **Set by your organization.**, and sign-in uses the policy app
- [ ] Close and open NotifyVice: you are signed out. Nothing about the sign-in is in `HKEY_CURRENT_USER\Software\NotifyVice`

## 8. Start page, header and history

- [ ] A new profile (no `HKEY_CURRENT_USER\Software\NotifyVice`): the Start page opens with four cards, and the theme is Vice
- [ ] A profile that had the older NotifyVice and settings but no theme: it keeps the System theme
- [ ] **Look around** adds Contoso (demo) for this run. Close and open NotifyVice: it is not there
- [ ] The last five sent messages show below the cards once a tenant is signed in
- [ ] Select a message in Sent, change tab, then Back (Alt+Left and the mouse button): you are on the Sent tab with that message selected. Forward goes the other way
- [ ] Close NotifyVice on the Sent tab and open it again: it opens on the Sent tab
- [ ] Make the window narrow: Refresh and the theme button move into **More** first, Tenant last
- [ ] The theme button steps through all six themes and System. Settings > Appearance has the picker
- [ ] Scroll bars on the Start page, Settings and What's new use the theme. The tables keep the Windows scroll bar

## 9. Settings, Help and Report a problem

- [ ] Settings: search `dark`, `expiry` and `client id` find the settings. Change one, see it in **Changed**, press **Reset**
- [ ] A setting fixed by a policy shows **Set by your organization.** and cannot be changed (try `Layout` and `DisableUpdateCheck`)
- [ ] F1 opens the Help menu with Welcome, What's new, Keyboard shortcuts, Command line, Report a problem, Suggest a feature, NotifyVice on GitHub and About
- [ ] The keyboard shortcuts page lists Alt+Left, Ctrl+K and Ctrl+Shift+C, and shows Alt+1 only in the new layout
- [ ] **Report a problem** with a tenant signed in, a brand and a sent message: the text shown has no tenant name or ID, no domain, no device, group, user or brand name, no message title or text, and no PC, user or domain name. Check the mail and GitHub versions too
- [ ] The same in the demo and with no tenant: the text says which mode it was

## 10. Copy for ticket and export

- [ ] Select a sent message and press Ctrl+Shift+C: the text has the header and one row per device, and ends with the legend
- [ ] Select two devices in the results, copy again: only those two
- [ ] Export results as CSV: open it in Excel. Umlauts are right, times are ISO, and a title that starts with `=` shows as text
- [ ] Export results as HTML: open it in a browser in light and dark mode. View the source: no `<script`
- [ ] Export the sent list as CSV

## 11. The new layout and the command palette

- [ ] **Try the new UI** on the Start page switches to the new layout without reading the devices again. **Classic layout** on Home switches back
- [ ] The sidebar has Home, Compose, Devices, Sent and Activity, Tools with Test on this PC, Brands and Tenants, and Settings and Help at the bottom. Settings opens the Settings window
- [ ] Alt+1 to Alt+5 and Alt+Home move between pages, and Ctrl+B folds the sidebar. The sidebar folds by itself in a narrow window
- [ ] Home shows the tenant, the five newest messages with their reach, quick actions and waiting devices
- [ ] `NotifyVice.exe --layout new --fold` starts folded in the new layout
- [ ] The policy `Layout` = `New` and `Classic`: the layout is fixed, no switch shows, and `--layout` is ignored
- [ ] Ctrl+K and Ctrl+P open the palette in both layouts. Find a page, New message, Test on this PC, a theme, a sent message by title and a setting
- [ ] Unplug the network, press F5: the lists stay, and the banner says "No connection - showing what was read at ..." with **Retry**. Plug it in and press Retry

## 12. Updates and the MSI

- [ ] With a newer release on GitHub: at once after start the card on the Start page and on Home says "<version> is ready" with **Update**, **What's new** and **Check now**, and the status bar says a new version is out, with **Install**
- [ ] The card shows "Up to date, checked at <time>" when there is nothing newer, "GitHub could not be reached" with **Check again** with no network, and "Updates are managed by your organization" with `DisableUpdateCheck` = 1
- [ ] **Update** on the card looks at the release again and installs what it finds; **Check now** in Settings shows its answer on the card when Home is open
- [ ] **Install** shows the update dialog with release notes. Install again: the **Updating NotifyVice** window shows five steps, Windows asks for administrator rights once, and NotifyVice opens again in the new version
- [ ] Start an update while a message is being sent: it says it installs when the send has finished
- [ ] A failed update (refuse the administrator prompt): the window names the error, the install log path, and has **Retry**, **Show the log** and **Release page**
- [ ] A release without `SHA256SUMS.txt` is not offered as an update
- [ ] The policy `DisableUpdateCheck` = 1: no check, no note, and the Settings row is locked
- [ ] **MSI upgrade 0.0.2 to 3.0.0**: install the 0.0.2 MSI, open it with a tenant and a brand, then run the 3.0.0 MSI while NotifyVice is open. It closes, the 3.0.0 files are installed, and the tenant, brands and sent list are still there. The product code of 3.0.0 is the detection rule in Intune
- [ ] `msiexec /x {product code} /qn` removes it

## 13. Usage data

- [ ] On a fresh profile NotifyVice asks once about usage data. **No thanks** hides the question for good
- [ ] Settings > Data and privacy > **What is sent** shows the text: version, Windows build, theme, language and counts, and no message text, titles, links, tenant, device, group, user or brand names
- [ ] Turn it on, use NotifyVice, and check that nothing is sent as SYSTEM, from the command line, or with `--shot`
- [ ] The policy `DisableUsageData` = 1: no question, no counting, and the Settings row says your organization has turned it off

## Things to look for

- Is the time from Send to the message on screen acceptable for Now?
- Do messages show when the user has do not disturb or focus on?
- Any device that reports Failed: copy the output from the Sent tab.
- Anything in Settings, the new layout or the update window that looks cut off or unreadable in one of the six themes, in a narrow window, or at 150% scaling.
