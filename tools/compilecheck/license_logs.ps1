$ErrorActionPreference = 'SilentlyContinue'

$files = @(
    "$env:LOCALAPPDATA\Unity\Unity.Licensing.Client.log",
    "$env:LOCALAPPDATA\Unity\Unity.Entitlements.Audit.log"
)

foreach ($f in $files) {
    Write-Output ('=== ' + $f + ' ===')
    if (Test-Path $f) {
        Get-Content $f -Tail 40 -Encoding UTF8 | ForEach-Object { Write-Output $_ }
    } else {
        Write-Output 'missing'
    }
    Write-Output ''
}

Write-Output '=== licenses\packages ==='
Get-ChildItem "$env:LOCALAPPDATA\Unity\licenses\packages" -Recurse -Force |
    ForEach-Object { Write-Output ("{0}  {1} bytes  {2}" -f $_.Name, $_.Length, $_.LastWriteTime) }

Write-Output ''
Write-Output '=== config ==='
Get-ChildItem "$env:LOCALAPPDATA\Unity\config" -Recurse -Force |
    ForEach-Object { Write-Output $_.FullName }
