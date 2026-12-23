Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System
Add-Type -Namespace CapsLockTray -Name NativeMethods -MemberDefinition @'
    [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
    public static extern bool DestroyIcon(System.IntPtr handle);
'@

# Keep only one tray process running, even if the launcher is opened repeatedly.
$createdNew = $false
$instanceMutex = [System.Threading.Mutex]::new($true, 'Local\CapsLockTray-9A51E6F2', [ref]$createdNew)
if (-not $createdNew) {
    $instanceMutex.Dispose()
    exit
}

[System.Windows.Forms.Application]::EnableVisualStyles()

function New-CapsLockIcon([bool]$isOn, [int]$frame = 0) {
    $size = 32
    $bitmap = [System.Drawing.Bitmap]::new($size, $size)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.Clear([System.Drawing.Color]::Transparent)

    $background = if ($isOn) {
        [System.Drawing.Color]::FromArgb(25, 142, 86)
    } else {
        [System.Drawing.Color]::FromArgb(78, 85, 96)
    }
    $brush = [System.Drawing.SolidBrush]::new($background)
    $graphics.FillEllipse($brush, 1, 1, 30, 30)

    if ($isOn) {
        $pulse = @([single]0.65, 1.15, 1.75, 2.35, 2.35, 1.75, 1.15, 0.65)[$frame % 8]
        $ringAlpha = [Math]::Max(55, 210 - [int](($pulse - 0.65) * 55))
        $ringPen = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb($ringAlpha, [System.Drawing.Color]::White), $pulse)
        $graphics.DrawEllipse($ringPen, 3, 3, 26, 26)
        $ringPen.Dispose()
    }

    $font = [System.Drawing.Font]::new('Segoe UI', 17, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
    $textBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::White)
    $format = [System.Drawing.StringFormat]::new()
    $format.Alignment = [System.Drawing.StringAlignment]::Center
    $format.LineAlignment = [System.Drawing.StringAlignment]::Center
    $graphics.DrawString('C', $font, $textBrush, [System.Drawing.RectangleF]::new(0, 0, 32, 32), $format)

    $handle = $bitmap.GetHicon()
    $icon = [System.Drawing.Icon]::FromHandle($handle).Clone()
    [CapsLockTray.NativeMethods]::DestroyIcon($handle) | Out-Null
    $format.Dispose()
    $textBrush.Dispose()
    $font.Dispose()
    $brush.Dispose()
    $graphics.Dispose()
    $bitmap.Dispose()
    return $icon
}

$tray = [System.Windows.Forms.NotifyIcon]::new()
$tray.Visible = $true
$tray.Text = 'Caps Lock is OFF'
$tray.Icon = New-CapsLockIcon $false

$menu = [System.Windows.Forms.ContextMenuStrip]::new()
$stateItem = [System.Windows.Forms.ToolStripMenuItem]::new('Caps Lock is OFF')
$stateItem.Enabled = $false
$menu.Items.Add($stateItem) | Out-Null
$menu.Items.Add([System.Windows.Forms.ToolStripSeparator]::new()) | Out-Null
$exitItem = [System.Windows.Forms.ToolStripMenuItem]::new('Exit')
$menu.Items.Add($exitItem) | Out-Null
$tray.ContextMenuStrip = $menu

$script:lastState = [bool][Console]::CapsLock
$script:animationFrame = 0
$appDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
$script:onPlayer = [System.Media.SoundPlayer]::new((Join-Path $appDirectory 'CapsLockOn.wav'))
$script:offPlayer = [System.Media.SoundPlayer]::new((Join-Path $appDirectory 'CapsLockOff.wav'))
$script:onPlayer.Load()
$script:offPlayer.Load()
$tray.Icon.Dispose()
$tray.Icon = New-CapsLockIcon $script:lastState $script:animationFrame
$label = if ($script:lastState) { 'Caps Lock is ON' } else { 'Caps Lock is OFF' }
$tray.Text = $label
$stateItem.Text = $label

$timer = [System.Windows.Forms.Timer]::new()
$timer.Interval = 200
$timer.Add_Tick({
    $current = [bool][Console]::CapsLock
    $changed = $current -ne $script:lastState
    $script:animationFrame = ($script:animationFrame + 1) % 8
    if ($changed) {
        $script:lastState = $current
        if ($current) {
            $script:onPlayer.PlaySync()
        } else {
            $script:offPlayer.PlaySync()
        }
        $newLabel = if ($current) { 'Caps Lock is ON' } else { 'Caps Lock is OFF' }
        $tray.Text = $newLabel
        $stateItem.Text = $newLabel
    }
    if ($current -or $changed) {
        $oldIcon = $tray.Icon
        $tray.Icon = New-CapsLockIcon $current $script:animationFrame
        $oldIcon.Dispose()
    }
})
$exitItem.Add_Click({
    $timer.Stop()
    $tray.Visible = $false
    $tray.Dispose()
    $timer.Dispose()
    $menu.Dispose()
    $script:onPlayer.Dispose()
    $script:offPlayer.Dispose()
    [System.Windows.Forms.Application]::ExitThread()
})

$timer.Start()
[System.Windows.Forms.Application]::Run()

