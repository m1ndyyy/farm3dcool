$ErrorActionPreference = 'SilentlyContinue'

Write-Output '=== LICENSE FILES ==='
$candidates = @(
    'C:\ProgramData\Unity\Unity_lic.ulf',
    'C:\ProgramData\Unity\Unity_v2.ulf',
    "$env:PROGRAMDATA\Unity\Unity_lic.ulf",
    "$env:LOCALAPPDATA\Unity\licenses",
    "$env:APPDATA\Unity\licenses",
    "$env:LOCALAPPDATA\UnityHub\logs"
)
foreach ($p in $candidates) {
    if (Test-Path $p) { Write-Output ("EXISTS: " + $p) } else { Write-Output ("MISSING: " + $p) }
}

Write-Output ''
Write-Output '=== ProgramData\Unity ==='
Get-ChildItem 'C:\ProgramData\Unity' -Force | ForEach-Object {
    Write-Output ("{0}  {1}  {2}" -f $_.Mode, $_.Name, $_.Length)
}

Write-Output ''
Write-Output '=== LICENSING CLIENT PROCESSES ==='
Get-Process | Where-Object { $_.ProcessName -like '*Licens*' -or $_.ProcessName -like '*Unity*' } |
    ForEach-Object { Write-Output ("{0}  pid={1}" -f $_.ProcessName, $_.Id) }
