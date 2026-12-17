# Roadmap

What is planned after NotifyVice 3.0.0. Everything released so far is in [CHANGELOG.md](CHANGELOG.md).

## Next

### Next release: version on the start page, and a check for updates at every start

The same in every Vice app (TrackVice, LogVice, PolicyVice, PxeVice, NotifyVice, DiagVice, and PackVice and PatchVice when they ship):

- **The start page shows the version.** At the top of the start page (Overview or Home), beside the app's name: the installed version, and the update state in plain words: "Up to date", "Checking for updates…", "NotifyVice X.Y.Z is out" with **Install**, or "Could not check: no connection" with **Try again**. The same place, words and look in every app.
- **A check at every start.** Each time the app opens it asks GitHub for the latest release in the background, a few seconds after the window is shown, without slowing the start. No skip because an earlier check was recent; while it stays open it checks again every 6 hours, as today.
- **Install looks again on click**, so a release whose files were attached after it was published still installs (as TrackVice 3.0.2 does).
- **Policy and settings stay in charge.** The existing "Check for updates" setting and its ADMX policy turn the check off; then the start page shows the version and "Updates are managed by your organization".
- **One shared piece of code** for the check, the words and the start-page line, so a fix in one app reaches the others.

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
