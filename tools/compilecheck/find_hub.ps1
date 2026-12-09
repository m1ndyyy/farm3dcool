$ErrorActionPreference = 'SilentlyContinue'

Write-Output '=== UNITY HUB EXECUTABLE ==='
$hubPaths = @(
    'C:\Program Files\Unity Hub\Unity Hub.exe',
    'C:\Program Files (x86)\Unity Hub\Unity Hub.exe',
    "$env:LOCALAPPDATA\Programs\Unity Hub\Unity Hub.exe",
    "$env:LOCALAPPDATA\Programs\unityhub\Unity Hub.exe"
)
foreach ($p in $hubPaths) {
    if (Test-Path $p) { Write-Output ("FOUND: " + $p) }
}

Write-Output ''
Write-Output '=== START MENU SHORTCUTS ==='
Get-ChildItem 'C:\ProgramData\Microsoft\Windows\Start Menu\Programs' -Recurse -Filter '*Unity*' |
    ForEach-Object { Write-Output $_.FullName }
Get-ChildItem "$env:APPDATA\Microsoft\Windows\Start Menu\Programs" -Recurse -Filter '*Unity*' |
    ForEach-Object { Write-Output $_.FullName }

Write-Output ''
Write-Output '=== APPDATA UNITYHUB ==='
Get-ChildItem "$env:APPDATA\UnityHub" -Force | ForEach-Object {
    Write-Output ("{0}  {1}" -f $_.Mode, $_.Name)
}

Write-Output ''
Write-Output '=== LOCALAPPDATA UNITYHUB ==='
Get-ChildItem "$env:LOCALAPPDATA\UnityHub" -Force -ErrorAction SilentlyContinue | ForEach-Object {
    Write-Output ("{0}  {1}" -f $_.Mode, $_.Name)
}

Write-Output ''
Write-Output '=== UNITY LICENSE CLIENT ==='
$lc = 'C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Data\Resources\Licensing\Client\Unity.Licensing.Client.exe'
if (Test-Path $lc) { Write-Output ("FOUND: " + $lc) } else { Write-Output 'NOT FOUND' }
