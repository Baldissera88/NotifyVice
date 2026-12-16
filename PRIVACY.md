# Privacy policy

NotifyVice sends your messages to your own Microsoft Intune tenant, and checks GitHub for updates. It has no server of its own and no tracking. The only thing that goes to the author is anonymous usage data, and only after you turn it on.

It only connects to these places, and each can be turned off:

| What | Where | When | Turn it off |
|---|---|---|---|
| Sign-in | `login.microsoftonline.com`, and a page on `localhost` that the browser returns to | Only when you press **Sign in** for a tenant | Do not sign in |
| Messages, devices, groups and results | `graph.microsoft.com` | Only after you sign in. NotifyVice creates, assigns, reads and deletes remediations, lists Windows devices and groups, and runs a remediation on devices you chose | Do not sign in |
| Update check | `api.github.com` | Eight seconds after start and every 6 hours while open. Only the request for the latest release is sent, nothing about you, the tenant or the messages | **Settings > Updates**, or the policy `DisableUpdateCheck` |
| Download of an update | `github.com` and GitHub's own download hosts | Only when you press **Install** | **Settings > Updates**, or the policy `DisableUpdateCheck` |
| Anonymous usage data | Azure Application Insights of the author, over HTTPS | Once a day, only after you turned it on | **Settings > Data and privacy**, or the policy `DisableUsageData` |
| Report a problem, Suggest a feature | Your web browser opens `github.com`, or your mail program opens | Only when you press one of them. You see the text before you send it, and names, IDs and links are removed from it | Do not press them |

Microsoft's and GitHub's own privacy statements apply to those connections: [Microsoft Privacy Statement](https://www.microsoft.com/privacy/privacystatement) and [GitHub General Privacy Statement](https://docs.github.com/site-policy/privacy-policies/github-general-privacy-statement).

## What goes to Microsoft Graph

The message you write goes into the remediation's detection script in your tenant, with its title, text, severity, link, sender, brand pictures and the time it is shown until. The remediation is named `NotifyVice | <title> | <time>`. Everyone who can read remediations in the tenant can read the message. Devices report back one line each, with the result, the user's name and the time, and NotifyVice reads those lines from the device run states. NotifyVice also reads the Windows devices and the groups of the tenant, to let you choose who gets a message, and the name and domains of the organization when you add a tenant.

**Find tenant** in Add tenant asks `login.microsoftonline.com` for the public sign-in metadata of the domain you typed, to find the tenant ID. Only the domain is sent, not the part before the @.

Tokens are kept in memory and never written to disk. They are gone when NotifyVice closes, and signing out of a tenant removes them at once.

## What goes to GitHub

The update check sends a request for the latest release of `Baldissera88/NotifyVice`, with the usual details of a web request, such as your IP address. An update you install is downloaded from the release, together with `SHA256SUMS.txt`. Nothing about you, the tenant or the messages is sent.

## Anonymous usage data

**It is off until you turn it on.** Nothing is counted or sent before that. NotifyVice asks once in total: on the Start page, or in a window at the third start, whichever comes first. The answers are **Turn on**, **No thanks** and **What is sent**. You can change your mind under **Settings > Data and privacy > Send anonymous usage data**.

**What is sent**, once a day, for each earlier day NotifyVice was used:

| Part | What it is |
|---|---|
| Install ID | A random number made when you turn usage data on. It is not made from anything on your PC. It is deleted when you turn usage data off, and a new one is made if you turn it on again |
| Version | The NotifyVice version, the day, and whether it was installed with the MSI or is the exe |
| Windows | The build and version of Windows, such as `26100` and `24H2`, and the .NET Framework release number |
| Look | The theme and the language of the user interface, such as `Vice` and `en-US` |
| Counts for the day | How many times you started NotifyVice, looked around with the demo tenant, signed in with the browser or with a code, added a tenant, sent a message now or at next check-in, to all devices, groups or chosen devices, as a notification or a window, with which severity, tested on this PC, used or edited a brand, read results, sent again, reused, withdrew or deleted a message, copied for a ticket, exported, opened LogVice, opened Settings or What's new, installed an update, switched layout, opened or ran the command palette, folded the sidebar, opened a page, and went Back or Forward. Only numbers |
| A crash | The next time NotifyVice starts after it crashed: the type of the exception, and the names of up to 8 NotifyVice methods in the stack, not the text of the message |

**What is never sent:** the text, title or link of a message, the name of a tenant, device, group, user or brand, how many devices a message reached, a tenant or client ID, a path, an address, or the name of the PC, the user or the domain. A message can only hold names from a fixed list. A test in the source checks that a message holds none of the computer name, user name or domain name.

**See it before it goes.** Settings > Data and privacy > **What is sent** shows the exact text of the next message.

**Where it goes:** Azure Application Insights of the author, over HTTPS, and the address of your PC is not kept. It is the same service LogVice and TrackVice use.

**When nothing is sent**, even when it is on: when NotifyVice runs as SYSTEM, in Windows PE, during Windows setup or the Enrollment Status Page, while a task sequence runs, from the command line, and in a run with `--shot`.

**Turn it off for everyone** with the policy **Turn off usage data**, the DWORD `DisableUsageData = 1` under `HKLM\SOFTWARE\Policies\NotifyVice`. NotifyVice then counts nothing, sends nothing, does not ask, and users cannot turn it on.

## Report a problem and Suggest a feature

They send nothing by themselves. NotifyVice shows the text first: the NotifyVice and Windows versions, whether you were in a tenant, in the demo or in none, and the last errors NotifyVice showed in this session. Names of tenants, devices, groups, users and brands, message titles, tenant and group IDs, e-mail addresses, links, and the name of the PC, the user and the domain are removed from it. Then you choose to open a GitHub issue or an e-mail. Only when the link cannot be opened, or the text is too long for it, NotifyVice copies the text to the clipboard so that you can paste it. You send it yourself.

## What stays on the PC

| What | Where | Removed by |
|---|---|---|
| Settings, the list of tenants (name, tenant ID, sender, optional client ID), window position and the usage data choice | `HKEY_CURRENT_USER\Software\NotifyVice` | Delete the key |
| The activity log: what NotifyVice created, sent, withdrew and deleted, and who did it | `%LOCALAPPDATA%\NotifyVice\NotifyVice.log` | Delete the file |
| A copy of each sent message, the devices it went to and the last results each device reported (device, user, result, time, first line of the output), also after the message is deleted from Intune | `%LOCALAPPDATA%\NotifyVice\Sent` | Delete the folder, or **Remove from this list** on a deleted message |
| The files of an update, and its log | `%LOCALAPPDATA%\NotifyVice\Updates` | Delete the folder. NotifyVice also clears old ones |
| Brands: sender, icon and banner | `%LOCALAPPDATA%\NotifyVice\Brands`, or the **Brand folder** you chose in Settings | Delete the folder |
| Files you save: exports, scripts | Where you save them | Delete the files |
| On each device that showed a message, in the profile of the user: the pictures of a brand, a record of which messages were shown, and the sender name of the notification | `%LOCALAPPDATA%\NotifyVice\Images`, `HKCU\Software\NotifyVice\Shown` and `HKCU\Software\Classes\AppUserModelId\NotifyVice` | Delete the folder and the keys |

**Sign-in tokens are not saved.** They are kept in memory until NotifyVice closes.

## Remove everything

1. Uninstall NotifyVice, or delete `NotifyVice.exe`.
2. Delete the folder `%LOCALAPPDATA%\NotifyVice`.
3. Delete the key `HKEY_CURRENT_USER\Software\NotifyVice`.
4. Delete the remediations that start with `NotifyVice |` in Intune under **Devices > Scripts and remediations**, or use **Clean up expired…** and **Delete** in the Sent tab before you remove NotifyVice.
5. If you turned usage data on, turn it off first under Settings > Data and privacy, so the install ID is deleted.
