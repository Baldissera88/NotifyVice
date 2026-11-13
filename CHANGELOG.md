# Changelog

## NotifyVice 0.0.1

13 November 2026. First version.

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
