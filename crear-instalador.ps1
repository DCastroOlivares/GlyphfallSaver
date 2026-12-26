# Builds GlyphfallSaver-<version>-Setup.exe: the screensaver and its fonts in a single file.
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot\compilar.ps1"
if ($LASTEXITCODE) { throw 'GlyphfallSaver.cs does not compile.' }

# Matrix Code NFI may not be redistributed: only the files listed here are packed.
$files = 'GlyphfallSaver.scr', 'LICENSE', 'LICENCIA.md', 'fonts/AlcarinTengwar-Regular.ttf', 'fonts/AlcarinTengwar-OFL.txt', 'fonts/TengwarArtano.ttf',
    'fonts/AurebeshAF-Canon.otf', 'fonts/CalligraphyDragonRunes_Medi.ttf', 'fonts/CalligraphyDragonRunes-OFL.txt',
    'fonts/VT323-Regular.ttf', 'fonts/VT323-OFL.txt', 'fonts/JetBrainsMono-Regular.ttf', 'fonts/JetBrainsMono-OFL.txt',
    'fonts/NewsCycle-Bold.ttf', 'fonts/NewsCycle-OFL.txt'
foreach ($f in $files) {
    if (!(Test-Path "$PSScriptRoot\$f")) { throw "$f is missing. Alcarin Tengwar is downloaded from the settings window of the screensaver." }
}

# The version is written once, in GlyphfallSaver.cs.
$attributes = Get-Content "$PSScriptRoot\GlyphfallSaver.cs" | Where-Object { $_ -match '^\[assembly:' }
$version = [regex]::Match("$attributes", 'AssemblyVersion\("(\d+\.\d+\.\d+)').Groups[1].Value
$shared = Join-Path ([IO.Path]::GetTempPath()) "GlyphfallSaver-version-$PID.cs"
Set-Content $shared (@('using System.Reflection;') + $attributes)
$output = "$PSScriptRoot\GlyphfallSaver-$version-Setup.exe"
# With an extension Windows knows, for whoever opens them in the installed folder.
$packed = @{ 'LICENSE' = 'LICENSE.txt'; 'LICENCIA.md' = 'LICENCIA.txt' }
$resources = $files | ForEach-Object { "/resource:$PSScriptRoot\$($_.Replace('/', '\')),$(if ($packed[$_]) { $packed[$_] } else { $_ })" }
try {
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ "/out:$output" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll $resources "$PSScriptRoot\instalador.cs" $shared
    if ($LASTEXITCODE) { throw 'instalador.cs does not compile.' }
}
finally { Remove-Item $shared }
Get-FileHash $output | Select-Object Hash, Path | Format-List
