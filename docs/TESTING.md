# Testing NotifyVice on a real tenant

NotifyVice 0.0.2 has only run with its demo tenant. The device script has been checked with PowerShell, but not yet on Windows with Intune. Test in a tenant with a few pilot devices first, and note anything that does not match.

## Before you start

1. An Intune administrator account, or a custom role that can create and assign remediations (Device configurations) and run them (Remote tasks: Run remediation).
2. Two or three Windows devices with Windows Enterprise E3 or E5 (or another license that includes remediations), Entra joined or hybrid joined, with a user signed in.
3. Add the tenant in NotifyVice and sign in. Approve the permissions when asked, or have a Global Administrator grant admin consent for Microsoft Graph Command Line Tools.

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

- [ ] Send again to waiting runs it on devices that have not reported. Users who saw it do not see it again
- [ ] Withdraw: a device that had not shown it reports Withdrawn, and the notification is removed from the notification center where it was still there
- [ ] Delete removes the remediation from Intune
- [ ] A message sent by another admin from NotifyVice shows in the list, with title, target and who sent it

## 6. Several tenants

- [ ] Add a second tenant, switch with the tenant button, sign in. Each tenant shows its own devices and sent messages
- [ ] Sign out of one tenant: the other stays signed in

## Things to look for

- Is the time from Send to the message on screen acceptable for Now?
- Do messages show when the user has do not disturb or focus on?
- Any device that reports Failed: copy the output from the Sent tab.
