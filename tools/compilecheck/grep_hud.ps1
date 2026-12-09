$root = 'C:\Users\yaros\Documents\farm3dcool-main\Assets\Scripts'
foreach ($f in @('UI\HUD.cs', 'Vehicles\VehicleManager.cs')) {
    $p = Join-Path $root $f
    $lines = [IO.File]::ReadAllLines($p, [Text.Encoding]::UTF8)
    Write-Output ("=== " + $f + " (" + $lines.Count + ") ===")
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match 'кадр|мс|Draw|render|Render|Instanti|коллайдер|Collider|Headline|Debug|debug|Diagnostic|Light|light|Фара|фара|Headlight') {
            Write-Output ("{0}: {1}" -f ($i + 1), $lines[$i].Trim())
        }
    }
    Write-Output ''
}
