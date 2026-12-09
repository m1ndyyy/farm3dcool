$p = 'C:\Users\yaros\Documents\farm3dcool-main\Assets\Scripts\Core\EnvironmentSystem.cs'
$lines = [IO.File]::ReadAllLines($p, [Text.Encoding]::UTF8)
Write-Output ("LINES=" + $lines.Count)
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match 'public |Daylight|TimeOfDay|Weather') {
        Write-Output ("{0}: {1}" -f ($i + 1), $lines[$i].Trim())
    }
}
