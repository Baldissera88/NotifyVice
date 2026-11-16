# Changelog

## NotifyVice 0.0.2

16 November 2026.

- **Test on this PC**: shows the message on your own PC exactly as a device shows it, and reports what the device would report. It needs no tenant and no sign-in, and is shown every time, so you can test again and again. Also `NotifyVice.exe /test` on the command line
- **Brands**: a sender name, an icon and a banner the team picks for each message, such as Service desk or Security. Manage them with Manage brands in Compose
- The icon is shown as the sender's icon in the notification and next to the sender in the window. The banner is shown across the top of both
- Pictures are cropped and compressed when they are chosen (icon 96 x 96 PNG up to 8 KB, banner 728 x 360 JPEG up to 24 KB), so a message stays under Microsoft's 64 KB guidance for a remediation script. Devices keep each picture once in `%LOCALAPPDATA%\NotifyVice\Images`
- **Brand folder** in Settings: point it at a synced Teams or OneDrive folder so the whole team shares the same brands
- Command line: `/brand <name>` uses a brand with `/test` or `/script`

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
