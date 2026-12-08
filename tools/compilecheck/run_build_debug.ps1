$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe'
$project = 'C:\Users\yaros\Documents\farm3dcool-main'
$testLog = 'C:\Users\yaros\Documents\farm3dcool-main\temp_build_log.txt'
$exitFile = 'C:\Users\yaros\Documents\farm3dcool-main\temp_build_exit.txt'

if (Test-Path $testLog) { Remove-Item $testLog -Force }
if (Test-Path $exitFile) { Remove-Item $exitFile -Force }

$unityArgs = @(
    '-batchmode',
    '-quit',
    '-projectPath', $project,
    '-executeMethod', 'Farm3D.Editor.MainSceneBuilder.BuildForBatch',
    '-logFile', $testLog
)

Write-Output "Starting Unity..."
$p = Start-Process -FilePath $unity -ArgumentList $unityArgs -NoNewWindow -PassThru -Wait
"EXIT=$($p.ExitCode)" | Out-File -FilePath $exitFile -Encoding utf8
Write-Output "Done, exit=$($p.ExitCode)"

if (Test-Path $testLog) {
    $lines = Get-Content $testLog -Encoding UTF8
    Write-Output ("Log lines: " + $lines.Count)
    Write-Output "--- last 20 lines ---"
    $lines | Select-Object -Last 20 | ForEach-Object { Write-Output $_ }
} else {
    Write-Output 'NO LOG FILE'
}
