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
    '/resource:assets/CapsLockTray-art.png,CapsLockTray.ProjectIcon.png'
    'CapsLockTrayApp.cs'
)

Push-Location $PSScriptRoot
try {
    & $compiler @arguments
    if ($LASTEXITCODE -ne 0) {
        throw "Compilation failed with exit code $LASTEXITCODE."
    }
} finally {
    Pop-Location
}
