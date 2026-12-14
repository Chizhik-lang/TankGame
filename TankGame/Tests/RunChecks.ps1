$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$bin = Join-Path $root 'TankGame\bin\Debug'
$game = Join-Path $bin 'TankGame.exe'
if (!(Test-Path $game)) {
    throw 'Build the Debug configuration in Visual Studio first (Ctrl+Shift+B).'
}
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (!(Test-Path $csc)) { throw '.NET Framework C# compiler not found.' }
$test = Join-Path $bin 'GameChecks.exe'
& $csc '/nologo' '/target:exe' "/out:$test" "/reference:$game" '/reference:System.Drawing.dll' '/reference:System.Windows.Forms.dll' (Join-Path $PSScriptRoot 'GameChecks.cs')
if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed.' }
try {
    & $test
    if ($LASTEXITCODE -ne 0) { throw 'Game checks failed.' }
} finally { Remove-Item $test -ErrorAction SilentlyContinue }
