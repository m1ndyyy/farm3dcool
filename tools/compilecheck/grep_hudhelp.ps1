$p = 'C:\Users\yaros\Documents\farm3dcool-main\Assets\Scripts\UI\HUD.cs'
$lines = [IO.File]::ReadAllLines($p, [Text.Encoding]::UTF8)
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match 'private (static )?(RectTransform|TextMeshProUGUI|Image) (Create|Build)') {
        $end = [Math]::Min($lines.Count - 1, $i + 9)
        for ($j = $i; $j -le $end; $j++) {
            Write-Output ("{0}: {1}" -f ($j + 1), $lines[$j])
            if ($lines[$j] -match '\)\s*$' -or $lines[$j] -match '\{\s*$') { if ($j -gt $i) { break } }
        }
        Write-Output '---'
    }
}
