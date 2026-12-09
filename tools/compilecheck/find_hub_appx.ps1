$ErrorActionPreference = 'SilentlyContinue'

Write-Output '=== UNITY HUB APPX ==='
$pkg = Get-AppxPackage -Name '*UnityHub*'
if ($pkg) {
    foreach ($p in $pkg) {
        Write-Output ("Name: " + $p.Name)
        Write-Output ("PackageFullName: " + $p.PackageFullName)
        Write-Output ("InstallLocation: " + $p.InstallLocation)
        Write-Output ("PackageFamilyName: " + $p.PackageFamilyName)
        $exe = Join-Path $p.InstallLocation 'Unity Hub.exe'
        Write-Output ("Exe exists: " + (Test-Path $exe))
    }
} else {
    Write-Output 'no appx package found'
}

Write-Output ''
Write-Output '=== LICENSE VERIFICATION JSON ==='
$lv = "$env:APPDATA\UnityHub\licenseVerification.json"
if (Test-Path $lv) {
    Get-Content $lv -Raw -Encoding UTF8
} else {
    Write-Output 'missing'
}
