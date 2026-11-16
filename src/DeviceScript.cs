namespace NotifyVice
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Text;
    using System.Text.RegularExpressions;

    // The PowerShell that Intune runs on each device as the detection script of the remediation.
    // It runs as the signed-in user, shows the message once, and writes one line that NotifyVice reads back.
    public static class DeviceScript
    {
        public static string For(Message m)
        {
            Dictionary<string, object> payload = Json.Obj(
                "id", m.Id,
                "title", m.Title.Trim(),
                "body", m.Body.Trim().Replace("\r\n", "\n"),
                "severity", m.Severity.ToString().ToLowerInvariant(),
                "display", m.Display.ToString().ToLowerInvariant(),
                "sender", m.Sender.Trim().Length > 0 ? m.Sender.Trim() : "IT",
                "linkText", m.LinkText.Trim().Length > 0 ? m.LinkText.Trim() : "Open link",
                "linkUrl", m.LinkUrl.Trim(),
                "expires", UnixSeconds(m.ExpiresUtc),
                "waitMinutes", (long)m.WaitMinutes,
                "style", m.Style,
                "test", m.Test,
                "iconFile", Brand.FileName(m.Icon, ".png"),
                "bannerFile", Brand.FileName(m.Banner, ".jpg"));
            string data = Convert.ToBase64String(Encoding.UTF8.GetBytes(Json.Serialize(payload)));
            // The pictures are kept out of the JSON, so they are base64 only once.
            return Template.Replace("{ID}", m.Id).Replace("{DATA}", data)
                .Replace("{ICON}", m.Icon != null ? Convert.ToBase64String(m.Icon) : "")
                .Replace("{BANNER}", m.Banner != null ? Convert.ToBase64String(m.Banner) : "")
                .Replace("\n", "\r\n");
        }

        // Replaces a sent message, so devices that have not shown it yet report it as withdrawn.
        public static string Withdrawn(string id)
        {
            return WithdrawnTemplate.Replace("{ID}", id ?? "").Replace("\n", "\r\n");
        }

        // The remediation script. Detection always reports that nothing needs fixing, so this never runs.
        public const string Remediation = "# NotifyVice shows the message in the detection script. There is nothing to remediate.\r\nexit 0\r\n";

        // Microsoft's guidance is to keep a remediation script under 64 KB. Every assigned script also counts towards
        // the policy each device downloads, so NotifyVice keeps a message with icon and banner below this.
        public const int MaxLength = 64 * 1024;

        public static long UnixSeconds(DateTime utc)
        {
            return (long)(utc.ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
        }

        public static string Base64(string script)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(script));
        }

        static readonly Regex Line = new Regex(@"NotifyVice\s+[^:]*:\s*(?<status>\w+)(?:;\s*user=(?<user>[^;]*))?(?:;\s*at=(?<at>[^;\s]*))?(?:;\s*(?<detail>.*))?", RegexOptions.CultureInvariant);

        // Reads the line the script wrote. detectionState is what Intune reported for the run.
        public static void Read(Receipt r, string output, string error, string detectionState)
        {
            r.Output = ((output ?? "").Trim() + (string.IsNullOrEmpty(error) ? "" : "\n" + error.Trim())).Trim();
            Match x = Line.Match(output ?? "");
            if (x.Success)
            {
                switch (x.Groups["status"].Value.ToLowerInvariant())
                {
                    case "shown": r.Result = ResultKind.Shown; break;
                    case "acknowledged": r.Result = ResultKind.Acknowledged; break;
                    case "notacknowledged": r.Result = ResultKind.NotAcknowledged; break;
                    case "alreadyshown": r.Result = ResultKind.AlreadyShown; break;
                    case "expired": r.Result = ResultKind.Expired; break;
                    case "withdrawn": r.Result = ResultKind.Withdrawn; break;
                    case "nouser": r.Result = ResultKind.NoUser; break;
                    default: r.Result = ResultKind.Failed; break;
                }
                string user = x.Groups["user"].Value.Trim();
                if (user.Length > 0) r.User = user;
                DateTime at;
                if (DateTime.TryParse(x.Groups["at"].Value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out at)) r.TimeUtc = at;
                return;
            }
            string state = (detectionState ?? "").ToLowerInvariant();
            if (state == "scripterror" || state == "fail" || !string.IsNullOrEmpty(error)) r.Result = ResultKind.Failed;
            else r.Result = ResultKind.Waiting;
        }

        const string Template = @"# NotifyVice message {ID}
# Runs as the signed-in user. Shows the message once and writes one line with the result.

$ErrorActionPreference = 'Stop'
$data = '{DATA}'
$message = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($data)) | ConvertFrom-Json
$iconData = '{ICON}'
$bannerData = '{BANNER}'
$user = [Security.Principal.WindowsIdentity]::GetCurrent().Name
$stateKey = 'HKCU:\Software\NotifyVice\Shown'

function Write-Result {
    param(
        [string]$Status,
        [string]$Detail
    )
    $line = 'NotifyVice {0}: {1}; user={2}; at={3}' -f $message.id, $Status, $user, [DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ')
    if ($Detail) {
        $line += '; ' + ($Detail -replace '[\r\n]+', ' ')
    }
    Write-Output $line
}

function Save-Image {
    param(
        [string]$Data,
        [string]$Name
    )
    if (-not $Data -or $Name -notmatch '^[0-9a-f]{16}\.(png|jpg)$') {
        return $null
    }
    $folder = Join-Path -Path $env:LOCALAPPDATA -ChildPath 'NotifyVice\Images'
    $path = Join-Path -Path $folder -ChildPath $Name
    if (-not (Test-Path -Path $path)) {
        New-Item -Path $folder -ItemType Directory -Force | Out-Null
        [IO.File]::WriteAllBytes($path, [Convert]::FromBase64String($Data))
    }
    return $path
}

function ConvertTo-FileUri {
    param([string]$Path)
    $uri = New-Object -TypeName System.Uri -ArgumentList $Path, ([System.UriKind]::RelativeOrAbsolute)
    if ($uri.IsAbsoluteUri) {
        return $uri.AbsoluteUri
    }
    return 'file:///' + ($Path.TrimStart('/') -replace '\\', '/')
}

function Show-Notification {
    $appId = 'NotifyVice'
    $appKey = 'HKCU:\Software\Classes\AppUserModelId\NotifyVice'
    New-Item -Path $appKey -Force | Out-Null
    Set-ItemProperty -Path $appKey -Name 'DisplayName' -Value $message.sender
    Set-ItemProperty -Path $appKey -Name 'ShowInSettings' -Value 0 -Type DWord
    if ($iconPath) {
        Set-ItemProperty -Path $appKey -Name 'IconUri' -Value $iconPath
    }
    else {
        Remove-ItemProperty -Path $appKey -Name 'IconUri' -ErrorAction SilentlyContinue
    }

    $images = ''
    if ($bannerPath) {
        $images += '<image placement=""hero"" src=""{0}""/>' -f [Security.SecurityElement]::Escape((ConvertTo-FileUri -Path $bannerPath))
    }
    if ($iconPath) {
        $images += '<image placement=""appLogoOverride"" hint-crop=""circle"" src=""{0}""/>' -f [Security.SecurityElement]::Escape((ConvertTo-FileUri -Path $iconPath))
    }

    $scenario = ''
    $sound = 'ms-winsoundevent:Notification.Default'
    if ($message.severity -eq 'warning') {
        $scenario = ' scenario=""reminder""'
        $sound = 'ms-winsoundevent:Notification.Reminder'
    }
    elseif ($message.severity -eq 'urgent') {
        $scenario = ' scenario=""reminder""'
        if ([Environment]::OSVersion.Version.Build -ge 22621) {
            $scenario = ' scenario=""urgent""'
        }
        $sound = 'ms-winsoundevent:Notification.Reminder'
    }

    $actions = ''
    if ($message.linkUrl) {
        $actions += '<action content=""{0}"" activationType=""protocol"" arguments=""{1}""/>' -f [Security.SecurityElement]::Escape($message.linkText), [Security.SecurityElement]::Escape($message.linkUrl)
    }
    $actions += '<action content=""OK"" activationType=""system"" arguments=""dismiss""/>'

    $toastXml = '<toast{0} duration=""long""><visual><binding template=""ToastGeneric""><text>{1}</text><text>{2}</text><text placement=""attribution"">{3}</text>{6}</binding></visual><actions>{4}</actions><audio src=""{5}""/></toast>' -f $scenario, [Security.SecurityElement]::Escape($message.title), [Security.SecurityElement]::Escape($message.body), [Security.SecurityElement]::Escape($message.sender), $actions, $sound, $images

    [void][Windows.UI.Notifications.ToastNotificationManager, Windows.UI.Notifications, ContentType = WindowsRuntime]
    [void][Windows.Data.Xml.Dom.XmlDocument, Windows.Data.Xml.Dom.XmlDocument, ContentType = WindowsRuntime]
    $xml = New-Object -TypeName Windows.Data.Xml.Dom.XmlDocument
    $xml.LoadXml($toastXml)
    $toast = New-Object -TypeName Windows.UI.Notifications.ToastNotification -ArgumentList $xml
    $toast.Tag = $message.id
    $toast.Group = 'NotifyVice'
    $toast.ExpirationTime = [DateTimeOffset]::FromUnixTimeSeconds($message.expires)
    [Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier($appId).Show($toast)
}

function Get-Palette {
    $style = $message.style
    if ($style -ne 'light' -and $style -ne 'dark' -and $style -ne 'vice') {
        $style = 'light'
        $personalize = Get-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize' -Name 'AppsUseLightTheme' -ErrorAction SilentlyContinue
        if ($personalize -and $personalize.AppsUseLightTheme -eq 0) {
            $style = 'dark'
        }
    }
    $palettes = @{
        light = @{ Bg = 'EEF1F6'; Card = 'FFFFFF'; Border = 'D5DAE3'; Text = '111418'; Text2 = '454B54'; Text3 = '6E7580'; information = '005FB8'; warning = '9D5D00'; urgent = 'C42B1C' }
        dark  = @{ Bg = '191B20'; Card = '24272D'; Border = '363A42'; Text = 'F5F7FA'; Text2 = 'D3D7DE'; Text3 = 'A2A8B2'; information = '60CDFF'; warning = 'FCE100'; urgent = 'FF99A4' }
        vice  = @{ Bg = '120D26'; Card = '1C1535'; Border = '352A60'; Text = 'FFF5FD'; Text2 = 'E6D5F7'; Text3 = 'B39CD6'; information = '00EEFE'; warning = 'FFB36B'; urgent = 'FF4FB4' }
    }
    $palette = @{}
    foreach ($entry in $palettes[$style].GetEnumerator()) {
        $palette[$entry.Key] = [System.Drawing.ColorTranslator]::FromHtml('#' + $entry.Value)
    }
    $palette.Severity = $palette[$message.severity]
    if (-not $palette.Severity) {
        $palette.Severity = $palette.information
    }
    $luminance = 0.299 * $palette.Severity.R + 0.587 * $palette.Severity.G + 0.114 * $palette.Severity.B
    $palette.OnSeverity = [System.Drawing.Color]::White
    if ($luminance -gt 150) {
        $palette.OnSeverity = [System.Drawing.ColorTranslator]::FromHtml('#111418')
    }
    return $palette
}

function Show-Window {
    Add-Type -AssemblyName System.Windows.Forms
    Add-Type -AssemblyName System.Drawing
    [System.Windows.Forms.Application]::EnableVisualStyles()

    $palette = Get-Palette
    $iconFont = 'Segoe MDL2 Assets'
    if ([System.Drawing.FontFamily]::Families.Name -contains 'Segoe Fluent Icons') {
        $iconFont = 'Segoe Fluent Icons'
    }
    $glyph = [string][char]0xE946
    $label = 'Information'
    if ($message.severity -eq 'warning') {
        $glyph = [string][char]0xE7BA
        $label = 'Warning'
    }
    elseif ($message.severity -eq 'urgent') {
        $glyph = [string][char]0xE7BA
        $label = 'Urgent'
    }

    $form = New-Object -TypeName System.Windows.Forms.Form
    $form.Text = $message.sender
    $form.FormBorderStyle = 'None'
    $form.StartPosition = 'CenterScreen'
    $form.TopMost = $true
    $form.ShowInTaskbar = $true
    $form.BackColor = $palette.Bg
    $top = 0
    if ($bannerPath) {
        $top = 150
    }
    $form.ClientSize = New-Object -TypeName System.Drawing.Size -ArgumentList 560, (390 + $top)
    $form.Font = New-Object -TypeName System.Drawing.Font -ArgumentList 'Segoe UI', 10
    $form.Add_Paint({
        param($sender, $e)
        $pen = New-Object -TypeName System.Drawing.Pen -ArgumentList $palette.Border
        $e.Graphics.DrawRectangle($pen, 0, 0, $form.ClientSize.Width - 1, $form.ClientSize.Height - 1)
        $pen.Dispose()
    })

    $bar = New-Object -TypeName System.Windows.Forms.Panel
    $bar.SetBounds(0, 0, 560, 4)
    $bar.BackColor = $palette.Severity

    if ($iconPath) {
        $icon = New-Object -TypeName System.Windows.Forms.PictureBox
        $icon.Image = [System.Drawing.Image]::FromFile($iconPath)
        $icon.SizeMode = 'Zoom'
    }
    else {
        $icon = New-Object -TypeName System.Windows.Forms.Label
        $icon.Text = $glyph
        $icon.Font = New-Object -TypeName System.Drawing.Font -ArgumentList $iconFont, 14
        $icon.ForeColor = $palette.Severity
        $icon.TextAlign = 'MiddleCenter'
    }
    $icon.SetBounds(24, (22 + $top), 28, 28)

    $from = New-Object -TypeName System.Windows.Forms.Label
    $from.Text = $message.sender
    $from.ForeColor = $palette.Text3
    $from.SetBounds(60, (26 + $top), 330, 22)
    $from.AutoEllipsis = $true
    $from.UseMnemonic = $false

    $pill = New-Object -TypeName System.Windows.Forms.Label
    $pill.Text = $label
    $pill.Font = New-Object -TypeName System.Drawing.Font -ArgumentList 'Segoe UI Semibold', 9
    $pill.BackColor = $palette.Severity
    $pill.ForeColor = $palette.OnSeverity
    $pill.TextAlign = 'MiddleCenter'
    $pill.SetBounds(436, (24 + $top), 100, 24)

    $title = New-Object -TypeName System.Windows.Forms.Label
    $title.Text = $message.title
    $title.Font = New-Object -TypeName System.Drawing.Font -ArgumentList 'Segoe UI Semibold', 15
    $title.ForeColor = $palette.Text
    $title.SetBounds(24, (60 + $top), 512, 34)
    $title.AutoEllipsis = $true
    $title.UseMnemonic = $false

    $card = New-Object -TypeName System.Windows.Forms.Panel
    $card.SetBounds(24, (104 + $top), 512, 196)
    $card.BackColor = $palette.Card
    $card.Padding = New-Object -TypeName System.Windows.Forms.Padding -ArgumentList 16, 14, 8, 14

    $body = New-Object -TypeName System.Windows.Forms.TextBox
    $body.Text = $message.body -replace '\r?\n', ""`r`n""
    $body.Multiline = $true
    $body.ReadOnly = $true
    $body.BorderStyle = 'None'
    $body.BackColor = $palette.Card
    $body.ForeColor = $palette.Text2
    $body.ScrollBars = 'Vertical'
    $body.TabStop = $false
    $body.Dock = 'Fill'
    $card.Controls.Add($body)

    $ok = New-Object -TypeName System.Windows.Forms.Button
    $ok.Text = 'OK, I have read it'
    $ok.Font = New-Object -TypeName System.Drawing.Font -ArgumentList 'Segoe UI Semibold', 10
    $ok.SetBounds(356, (322 + $top), 180, 40)
    $ok.FlatStyle = 'Flat'
    $ok.FlatAppearance.BorderSize = 0
    $ok.BackColor = $palette.Severity
    $ok.ForeColor = $palette.OnSeverity
    $ok.Cursor = 'Hand'
    $ok.DialogResult = 'OK'
    $form.AcceptButton = $ok

    $form.Controls.AddRange(@($bar, $icon, $from, $pill, $title, $card, $ok))

    if ($bannerPath) {
        $source = [System.Drawing.Image]::FromFile($bannerPath)
        $picture = New-Object -TypeName System.Drawing.Bitmap -ArgumentList 558, 150
        $graphics = [System.Drawing.Graphics]::FromImage($picture)
        $graphics.InterpolationMode = 'HighQualityBicubic'
        $scale = [Math]::Max(558 / $source.Width, 150 / $source.Height)
        $width = [int]($source.Width * $scale)
        $height = [int]($source.Height * $scale)
        $graphics.DrawImage($source, [int]((558 - $width) / 2), [int]((150 - $height) / 2), $width, $height)
        $graphics.Dispose()
        $source.Dispose()
        $banner = New-Object -TypeName System.Windows.Forms.PictureBox
        $banner.Image = $picture
        $banner.SetBounds(1, 4, 558, 150)
        $form.Controls.Add($banner)
    }

    if ($message.linkUrl) {
        $link = New-Object -TypeName System.Windows.Forms.LinkLabel
        $link.Text = $message.linkText
        $link.AutoSize = $true
        $link.LinkColor = $palette.Severity
        $link.ActiveLinkColor = $palette.Text
        $link.LinkBehavior = 'HoverUnderline'
        $link.Location = New-Object -TypeName System.Drawing.Point -ArgumentList 24, (332 + $top)
        $link.Add_LinkClicked({ Start-Process -FilePath $message.linkUrl })
        $form.Controls.Add($link)
    }

    $drag = {
        param($sender, $e)
        if ($e.Button -eq 'Left') {
            $script:dragFrom = $e.Location
        }
    }
    $move = {
        param($sender, $e)
        if ($e.Button -eq 'Left' -and $script:dragFrom) {
            $form.Left += $e.X - $script:dragFrom.X
            $form.Top += $e.Y - $script:dragFrom.Y
        }
    }
    foreach ($control in @($form, $from, $title, $icon)) {
        $control.Add_MouseDown($drag)
        $control.Add_MouseMove($move)
    }

    $timer = New-Object -TypeName System.Windows.Forms.Timer
    $timer.Interval = [int]$message.waitMinutes * 60000
    $timer.Add_Tick({
        $timer.Stop()
        $form.DialogResult = 'Cancel'
        $form.Close()
    })
    $form.Add_Shown({
        $form.Activate()
        $ok.Focus()
        $timer.Start()
    })

    $result = $form.ShowDialog()
    $timer.Dispose()
    $form.Dispose()
    return ($result -eq [System.Windows.Forms.DialogResult]::OK)
}

try {
    if ($user -like 'NT AUTHORITY\*') {
        Write-Result -Status 'NoUser'
        exit 0
    }
    if ([DateTimeOffset]::UtcNow.ToUnixTimeSeconds() -gt $message.expires) {
        Write-Result -Status 'Expired'
        exit 0
    }
    if (-not $message.test) {
        $seen = Get-ItemProperty -Path $stateKey -Name $message.id -ErrorAction SilentlyContinue
        if ($seen) {
            Write-Result -Status 'AlreadyShown' -Detail ('first=' + $seen.($message.id))
            exit 0
        }
        New-Item -Path $stateKey -Force | Out-Null
        Set-ItemProperty -Path $stateKey -Name $message.id -Value ([DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ'))
    }

    $iconPath = Save-Image -Data $iconData -Name $message.iconFile
    $bannerPath = Save-Image -Data $bannerData -Name $message.bannerFile

    if ($message.display -eq 'window') {
        if (Show-Window) {
            Write-Result -Status 'Acknowledged'
        }
        else {
            Write-Result -Status 'NotAcknowledged' -Detail ('closed after {0} min' -f $message.waitMinutes)
        }
    }
    else {
        Show-Notification
        Write-Result -Status 'Shown'
    }
    exit 0
}
catch {
    Write-Result -Status 'Failed' -Detail $_.Exception.Message
    exit 1
}
";

        const string WithdrawnTemplate = @"# NotifyVice message {ID}, withdrawn.
# Removes the notification if it is still in the notification center, and reports that the message was withdrawn.

$user = [Security.Principal.WindowsIdentity]::GetCurrent().Name
try {
    [void][Windows.UI.Notifications.ToastNotificationManager, Windows.UI.Notifications, ContentType = WindowsRuntime]
    [Windows.UI.Notifications.ToastNotificationManager]::History.Remove('{ID}', 'NotifyVice', 'NotifyVice')
}
catch {
}
Write-Output ('NotifyVice {ID}: Withdrawn; user={0}; at={1}' -f $user, [DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ'))
exit 0
";
    }
}
