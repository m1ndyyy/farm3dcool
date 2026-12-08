$dn = 'C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Data\DotNetSdk\dotnet.exe'
Write-Output ('exists=' + (Test-Path $dn))
& $dn --list-sdks 2>&1 | ForEach-Object { Write-Output $_ }
Write-Output '--- runtimes ---'
& $dn --list-runtimes 2>&1 | ForEach-Object { Write-Output $_ }
