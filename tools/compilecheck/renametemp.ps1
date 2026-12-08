$temp = 'C:\Users\yaros\Documents\farm3dcool-main\Temp'
$old = 'C:\Users\yaros\Documents\farm3dcool-main\Temp_stale'
if (Test-Path $old) {
    try { Remove-Item -LiteralPath $old -Recurse -Force -ErrorAction Stop } catch { Write-Output ('old cleanup failed: ' + $_.Exception.Message) }
}
if (-not (Test-Path $temp)) {
    Write-Output 'NO_TEMP_DIR'
    exit
}
try {
    Rename-Item -LiteralPath $temp -NewName 'Temp_stale' -ErrorAction Stop
    Write-Output 'RENAMED_OK'
} catch {
    Write-Output ('RENAME_FAILED: ' + $_.Exception.Message)
}
if (Test-Path $temp) { Write-Output 'TEMP_STILL_EXISTS' } else { Write-Output 'TEMP_GONE' }
