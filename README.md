<p align="center"><img src="docs/images/logo.png" width="96" alt="NotifyVice logo"></p>

# NotifyVice

NotifyVice sends messages to Windows devices in Microsoft Intune: to every device, to Entra groups or to single devices, in one or more tenants. A message shows as a Windows notification, or as a window the user must confirm, and NotifyVice shows which devices showed it and who confirmed it.

It is a companion to [LogVice](https://github.com/Baldissera88/LogVice), [PolicyVice](https://github.com/Baldissera88/PolicyVice), [PxeVice](https://github.com/Baldissera88/PxeVice) and [TrackVice](https://github.com/Baldissera88/TrackVice): one portable exe, the same themes, and its activity log opens in LogVice.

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

A message sent now to groups or all devices is also assigned to run once, so devices that are off show it when they start. Turn that off in Settings. A user sees each message once, however often it runs, and nobody sees it after **Show until**.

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

Brands are kept in `%LOCALAPPDATA%\NotifyVice\Brands`. Set **Brand folder** in Settings to a synced Teams or OneDrive folder, so the whole team uses the same brands.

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

Results are read every 30 seconds while the tab is open. **Send again to waiting** runs it again on devices that have not reported, **Reuse** starts a new message with the same text, **Withdraw** stops devices that have not shown it yet from showing it, and **Delete** removes the remediation from Intune.

## Tenants and permissions

Add each tenant with its tenant ID or a domain such as `contoso.onmicrosoft.com`, and switch with the tenant button. NotifyVice signs in with a device code and the Microsoft Graph Command Line Tools app, or your own app registration per tenant. The tokens are kept in memory until NotifyVice closes.

Delegated Microsoft Graph permissions:

- `DeviceManagementConfiguration.ReadWrite.All` to create, assign, read and delete the remediations
- `DeviceManagementManagedDevices.Read.All` to list Windows devices
- `DeviceManagementManagedDevices.PrivilegedOperations.All` to run a remediation on a device
- `GroupMember.Read.All` to find groups and their members
- `User.Read` to sign in

The account also needs an Intune role that can create and assign remediations and run them, such as Intune Administrator, or a custom role with **Device configurations** and **Remote tasks: Run remediation**.

Remediations need Windows Enterprise or Education E3 or E5, Microsoft 365 F3, or Windows 365 Enterprise on the devices.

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

Test the device script on a device as a normal user before sending to many devices:

```powershell
.\NotifyVice.exe /script test.ps1 /window
powershell.exe -ExecutionPolicy Bypass -File .\test.ps1
```

## Download and install

Download `NotifyVice.exe` from [Releases](../../releases) to run it without installing, or `NotifyVice.msi` to install it for all users:

```powershell
msiexec /i NotifyVice.msi /qn
```

NotifyVice needs .NET Framework 4.5 or later, which Windows 10, Windows 11 and Windows Server 2016 and later already have.

## Building

On Windows, with the C# compiler that ships with .NET Framework:

```powershell
.\build.ps1          # NotifyVice.exe
.\build.ps1 -Msi     # and NotifyVice.msi, with WiX Toolset 3
```

On Linux, with Mono and msitools: `./build.sh` builds the exe, `./package.sh` the exe and the MSI, and `./tests/run.sh` runs the tests. The GitHub workflow builds both files, runs the tests and attaches the files to a release.

## License

NotifyVice is free to use, also at work and for customers, under the [Vice Tools License](LICENSE). The source code is public so you can see what NotifyVice does, but it may not be copied, changed or shared without permission. Versions up to 0.0.2 keep the MIT license they were released with.

For other uses or questions, write to [dbal.itx@gmail.com](mailto:dbal.itx@gmail.com).
