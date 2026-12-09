$ErrorActionPreference = 'SilentlyContinue'

Write-Output '=== C:\Program Files\Unity CONTENTS ==='
Get-ChildItem 'C:\Program Files\Unity' -Force | ForEach-Object {
    $target = ''
    if ($_.LinkType) { $target = ' -> ' + ($_.Target -join ',') }
    Write-Output ("{0}  {1}{2}" -f $_.Mode, $_.FullName, $target)
}

Write-Output ''
Write-Output '=== UNITY.exe UNDER C:\Program Files\Unity ==='
Get-ChildItem 'C:\Program Files\Unity' -Recurse -Filter 'Unity.exe' -Force |
    ForEach-Object { Write-Output $_.FullName }

Write-Output ''
Write-Output '=== HUB CONFIGS ==='
foreach ($f in @("$env:APPDATA\UnityHub\editors-v2.json", "$env:APPDATA\UnityHub\editors.json")) {
    if (Test-Path $f) {
        Write-Output ("--- " + $f)
        Get-Content $f -Raw
    }
}

Write-Output ''
Write-Output '=== LOCALAPPDATA\UnityHub CONTENTS ==='
Get-ChildItem "$env:LOCALAPPDATA\UnityHub" -Force | Select-Object -First 20 Name |
    ForEach-Object { Write-Output $_.Name }
