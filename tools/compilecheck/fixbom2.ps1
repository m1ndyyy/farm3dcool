$ErrorActionPreference = 'Stop'
$root = 'C:\Users\yaros\Documents\farm3dcool-main'
$files = @(
  'Assets\Scripts\Vehicles\VehicleLights.cs',
  'Assets\Scripts\Vehicles\TrailerGrainVisual.cs'
)
$utf8Bom = New-Object System.Text.UTF8Encoding($true)
foreach ($f in $files) {
  $p = Join-Path $root $f
  # Read as UTF-8 without BOM handling, then rewrite with BOM.
  $text = [IO.File]::ReadAllText($p, [Text.Encoding]::UTF8)
  [IO.File]::WriteAllText($p, $text, $utf8Bom)
  $b = [IO.File]::ReadAllBytes($p)
  $ok = ($b.Length -ge 3 -and $b[0] -eq 0xEF -and $b[1] -eq 0xBB -and $b[2] -eq 0xBF)
  Write-Output ("BOM={0}  {1}" -f $ok, $f)
}
