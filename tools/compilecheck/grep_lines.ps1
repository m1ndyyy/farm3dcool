$root = 'C:\Users\yaros\Documents\farm3dcool-main\Assets\Scripts'
$targets = @(
    'Vehicles\VehicleManager.cs',
    'UI\HUD.cs',
    'Core\Game.cs'
)
foreach ($t in $targets) {
    $p = Join-Path $root $t
    $lines = [IO.File]::ReadAllLines($p, [Text.Encoding]::UTF8)
    Write-Output ("=== " + $t + " ===")
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match 'SellPoint|ExternalCargo|SellPointMultiplier') {
            Write-Output ("{0}: {1}" -f ($i + 1), $lines[$i].Trim())
        }
    }
    Write-Output ''
}
