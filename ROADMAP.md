# Roadmap

What is planned after NotifyVice 3.1.0. Everything released so far is in [CHANGELOG.md](CHANGELOG.md).

## In the next release: version and updates on the Start page

The same in every Vice tool: LogVice, TrackVice, PolicyVice, PxeVice, NotifyVice and PackVice. One shared part, so it looks, reads and works the same everywhere, and a fix in one tool reaches the others.

- **The installed version on the Start page.** A small card at the top of the Start page (Home or Overview, in both layouts) shows the installed version, its build date and whether it is the MSI or the exe, for example "Installed: 3.1.0 (MSI), 16 December 2026".
- **A check every time NotifyVice opens.** NotifyVice asks GitHub for the latest release right after the window is shown, in the background so the start is not slower, and also when an earlier check was recent. While NotifyVice is open it still checks every 6 hours.
- **The answer on the card, in plain words:** "Checking for updates…", "Up to date, checked at 08:41", "3.2.0 is ready" with **Update** and **What's new**, "GitHub could not be reached" with **Check again**, or "Updates are managed by your organization". **Check now** is always on the card.
- **Update looks again on click**, so a release whose files were attached after it was published still installs.
- **The same rules as today.** Only published releases, no pre-releases or drafts. The setting **Check for updates** and the policy `DisableUpdateCheck` stay in charge. Nothing about you or the PC is sent, only the request for the latest release. No check on the command line, in demo and screenshot runs, as SYSTEM, in Windows PE, during Windows setup or in a task sequence.

## Next

### 1. Settings as a page in the new layout

**Settings** in the new layout opens the Settings window. A page inside the layout, like Home, would keep you where you are and apply a change at once.

- **A Settings page** with the same subjects, search, Changed list and Reset as the window.
- **One place for both layouts.** The window stays for the classic layout.

### 2. A ticket or reference on send

Messages often belong to a change or an incident. NotifyVice would keep that reference with the message.

- **A reference field in Compose**, such as an incident number, saved with the message and shown in the Sent list.
- **In Copy for ticket and Export**, so the text for a ticket and the report name the same reference.
- **Never on the device.** The reference stays in the remediation's name and in NotifyVice, not in the message the user sees, unless you choose to show it.

### 3. More confirm-window themes on devices

The window a user must confirm has four styles: System, Light, Dark and Vice. The app has six themes.

- **Terminal, Amber and Synthwave** as window styles, drawn the same way as the app themes.
- **The preview in Compose** shows each style as a device shows it.

### 4. Code signing

The exe and the MSI are unsigned, so SmartScreen warns on a download, and AppLocker or WDAC need your own certificate. Signing them would remove the first and make the second easier.

- **Sign the release build.** Sign `NotifyVice.exe` first, build the MSI around it, then sign the MSI, with a time stamp.
- **Keep the attestation.** The build provenance stays, so a download can still be checked against the repository.

### 5. LogVice opens NotifyVice's activity log at a message

The activity log already opens in LogVice. The next step is that it opens at the lines of the message you selected in Sent.

- **Open at the line.** LogVice already takes `--line`, `--time`, `--find` and `--filter`. What is left is to send the time of the send and the message ID as the text to find.

### 6. Saved drafts

A message you have not sent is lost when you close NotifyVice. Drafts would keep it.

- **Save as a draft** from Compose, and open it again from a list.
- **Drafts stay on your PC**, and can be shared through the brand folder if you choose.

### 7. Customers from Partner Center

For consultants who manage customers through Partner Center with granular delegated admin (GDAP): list the customer tenants from the partner tenant and add the ones you tick, without signing in to each one first.

- **Needs** the extra permission `DelegatedAdminRelationship.Read.All` in the partner tenant, so it would be an option, not the default.

Wishes are welcome: Help > Suggest a feature.
