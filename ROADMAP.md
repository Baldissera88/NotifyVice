# Roadmap

What is planned after NotifyVice 3.1.0. Everything released so far is in [CHANGELOG.md](CHANGELOG.md).

## In the next release: version and updates on the Start page

The same in every Vice tool: LogVice, TrackVice, PolicyVice, PxeVice, NotifyVice and PackVice.

- **The installed version on the Start page.** A small card on the Start page, in both layouts, shows the version that is installed and its build date, for example "Installed: 3.1.0, 16 December 2026".
- **A check when NotifyVice opens.** NotifyVice asks GitHub for the latest release as soon as it opens, and the card shows the answer: "Checking for updates…", "Up to date", "3.2.0 is ready" with **Update** and **What's new**, "GitHub could not be reached" with **Check again**, or "The update check is turned off by your organization".
- **The same rules as today.** Only published releases, no pre-releases. The setting and the policy `DisableUpdateCheck` still turn the check off, and the check every 6 hours while NotifyVice is open stays. Nothing about you or the PC is sent.
- **One shared part.** The card is made once and used in all the Vice tools, so it looks and works the same everywhere.

## Next

### Next release: version and update status on the start page

The start page shows which version is installed and whether it is the newest one, in the same place and with the same words in every Vice app: LogVice, TrackVice, PolicyVice, PxeVice, NotifyVice and PackVice.

- **A version card on the start page** (Home, and the Overview in the classic layout): the installed version, whether it is the MSI or the exe, and the update state in one line: *Checking for updates*, *Up to date, checked at 08:41*, *3.1.0 is available* with **Install** and **What's new**, *Could not check* (offline, with **Retry**), or *Update check turned off* (in Settings or by policy).
- **The check starts the moment the app opens**, not after a delay, and the card shows the answer as soon as it comes. While the app is open it still checks every 6 hours. It sends nothing but the request for the latest release.
- **Check now** on the card.
- **One shared card**: the same code and texts in every app, so a fix in one reaches the others.
- It respects `DisableUpdateCheck` and `DisableUpdateInstall`, and stays quiet on the command line, in screenshot and demo runs, as SYSTEM, in Windows PE and during setup, as the update check does today.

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
