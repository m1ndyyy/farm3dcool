$u = 'C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Data\Managed\UnityEngine'
Write-Output '--- Managed\UnityEngine : Unity*.dll ---'
Get-ChildItem -Path $u -Filter 'Unity*.dll' | ForEach-Object { Write-Output $_.Name }
$e = 'C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Data\Managed'
Write-Output '--- Managed root : *.dll ---'
Get-ChildItem -Path $e -Filter '*.dll' | ForEach-Object { Write-Output $_.Name }
