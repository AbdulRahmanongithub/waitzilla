# Builds the app, packs it, and makes dist\Waitzilla-Setup.exe (one file, nothing else needed).
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot; $dist = Join-Path $root 'dist'; $work = Join-Path ([IO.Path]::GetTempPath()) ('waitzilla-' + [Guid]::NewGuid().ToString('N'))
& (Join-Path $root 'build.cmd'); if ($LASTEXITCODE) { throw 'The app did not build.' }
[void](New-Item -ItemType Directory -Force $dist, "$work\files\music")
# Only the app and its own sample content: never config.json, uploaded photos or added songs.
Copy-Item "$root\Waitzilla.exe", "$root\waitzilla.ps1", "$root\start.cmd", "$root\stop.cmd" "$work\files"; Copy-Item "$root\builtin" "$work\files" -Recurse; Copy-Item "$root\music\zz-original-beat.wav", "$root\music\zz-polka-cat.wav" "$work\files\music"
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory("$work\files", "$work\payload.zip")
$f = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
& "$f\csc.exe" /nologo /target:winexe /optimize+ "/out:$dist\Waitzilla-Setup.exe" "/win32icon:$root\src\app.ico" "/lib:$f\WPF" /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll /r:System.Xaml.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll "/resource:$work\payload.zip,payload.zip" "$PSScriptRoot\Setup.cs"
$code = $LASTEXITCODE; Remove-Item $work -Recurse -Force; if ($code) { throw 'The installer did not build.' }
Get-Item "$dist\Waitzilla-Setup.exe" | Select-Object Name, @{ n = 'MB'; e = { [Math]::Round($_.Length / 1MB, 1) } }
