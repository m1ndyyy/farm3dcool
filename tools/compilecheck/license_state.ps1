$ErrorActionPreference = 'SilentlyContinue'

Write-Output '=== UNITY PROCESSES ==='
Get-Process | Where-Object {
    $_.ProcessName -like '*Unity*' -or $_.ProcessName -like '*Licens*'
} | ForEach-Object { Write-Output ("{0}  pid={1}  started={2}" -f $_.ProcessName, $_.Id, $_.StartTime) }

Write-Output ''
Write-Output '=== %LOCALAPPDATA%\Unity\licenses ==='
$lic = "$env:LOCALAPPDATA\Unity\licenses"
if (Test-Path $lic) {
    Get-ChildItem $lic -Force | ForEach-Object {
        Write-Output ("{0}  {1}  {2} bytes  {3}" -f $_.Mode, $_.Name, $_.Length, $_.LastWriteTime)
    }
} else {
    Write-Output 'folder missing'
}

Write-Output ''
Write-Output '=== %LOCALAPPDATA%\Unity (root) ==='
Get-ChildItem "$env:LOCALAPPDATA\Unity" -Force | ForEach-Object {
    Write-Output ("{0}  {1}  {2}" -f $_.Mode, $_.Name, $_.LastWriteTime)
}

Write-Output ''
Write-Output '=== C:\ProgramData\Unity ==='
Get-ChildItem 'C:\ProgramData\Unity' -Force | ForEach-Object {
    Write-Output ("{0}  {1}  {2} bytes" -f $_.Mode, $_.Name, $_.Length)
}

Write-Output ''
Write-Output '=== Licensing Client state dirs ==='
$dirs = @(
    "$env:LOCALAPPDATA\Unity\licensing",
    "$env:LOCALAPPDATA\UnityHub\licenses",
    "$env:PROGRAMDATA\Unity\config"
)
foreach ($d in $dirs) {
    if (Test-Path $d) {
        Write-Output ("EXISTS: " + $d)
        Get-ChildItem $d -Force | ForEach-Object { Write-Output ("   " + $_.Name) }
    } else {
        Write-Output ("MISSING: " + $d)
    }
}
