$root = 'C:\Users\yaros\Documents\farm3dcool-main\Assets\Scripts'
$files = Get-ChildItem -Path $root -Recurse -Filter *.cs
$bad = 0
foreach ($f in $files) {
    $b = [IO.File]::ReadAllBytes($f.FullName)
    if (-not ($b.Length -ge 3 -and $b[0] -eq 0xEF -and $b[1] -eq 0xBB -and $b[2] -eq 0xBF)) {
        Write-Output ("NO-BOM: " + $f.FullName)
        $bad++
    }
}
Write-Output ("checked=" + $files.Count + " nobom=" + $bad)
