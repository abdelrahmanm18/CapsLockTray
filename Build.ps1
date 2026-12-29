$ErrorActionPreference = 'Stop'

$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path -LiteralPath $compiler)) {
    throw 'The .NET Framework C# compiler was not found.'
}

$arguments = @(
    '/nologo'
    '/target:winexe'
    '/optimize+'
    '/out:CapsLockTray.exe'
    '/win32icon:assets/CapsLockTray.ico'
    '/reference:System.dll'
    '/reference:System.Drawing.dll'
    '/reference:System.Windows.Forms.dll'
    '/resource:CapsLockOn.wav,CapsLockTray.CapsLockOn.wav'
    '/resource:CapsLockOff.wav,CapsLockTray.CapsLockOff.wav'
    'CapsLockTrayApp.cs'
)

Push-Location $PSScriptRoot
try {
    $iconSource = @'
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
internal static class IconBuilder {
    [DllImport("user32.dll", SetLastError = true)] private static extern bool DestroyIcon(IntPtr handle);
    private static void Main(string[] args) {
        using (Bitmap bitmap = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
        using (Graphics graphics = Graphics.FromImage(bitmap)) {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Color.Transparent);
            using (SolidBrush background = new SolidBrush(Color.FromArgb(25, 142, 86)))
                graphics.FillEllipse(background, 1, 1, 30, 30);
            using (Font font = new Font("Segoe UI", 17, FontStyle.Bold, GraphicsUnit.Pixel))
            using (SolidBrush foreground = new SolidBrush(Color.White))
            using (StringFormat format = new StringFormat()) {
                format.Alignment = StringAlignment.Center;
                format.LineAlignment = StringAlignment.Center;
                graphics.DrawString("C", font, foreground, new RectangleF(0, 0, 32, 32), format);
            }
            IntPtr handle = bitmap.GetHicon();
            try { using (Icon icon = (Icon)Icon.FromHandle(handle).Clone()) using (FileStream output = File.Create(args[0])) icon.Save(output); }
            finally { DestroyIcon(handle); }
        }
    }
}
'@
    $iconBuilderSource = Join-Path $env:TEMP 'CapsLockTrayIconBuilder.cs'
    $iconBuilderExe = Join-Path $env:TEMP 'CapsLockTrayIconBuilder.exe'
    Set-Content -LiteralPath $iconBuilderSource -Value $iconSource -Encoding ASCII
    try {
        & $compiler '/nologo' '/target:exe' "/out:$iconBuilderExe" '/reference:System.Drawing.dll' $iconBuilderSource
        if ($LASTEXITCODE -ne 0) { throw "Icon compilation failed with exit code $LASTEXITCODE." }
        & $iconBuilderExe (Join-Path $PSScriptRoot 'assets\CapsLockTray.ico')
        if ($LASTEXITCODE -ne 0) { throw "Icon generation failed with exit code $LASTEXITCODE." }
    } finally {
        Remove-Item -LiteralPath $iconBuilderSource, $iconBuilderExe -Force -ErrorAction SilentlyContinue
    }

    & $compiler @arguments
    if ($LASTEXITCODE -ne 0) {
        throw "Compilation failed with exit code $LASTEXITCODE."
    }
} finally {
    Pop-Location
}
