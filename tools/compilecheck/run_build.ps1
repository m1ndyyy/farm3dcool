$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe'
$project = 'C:\Users\yaros\Documents\farm3dcool-main'
$log = Join-Path $project 'stage7_build_log.txt'
$exitFile = Join-Path $project 'stage7_build_exit.txt'

if (Test-Path $exitFile) { Remove-Item $exitFile -Force }
if (Test-Path $log) { Remove-Item $log -Force }

$unityArgs = @(
    '-batchmode',
    '-quit',
    '-projectPath', $project,
    '-executeMethod', 'Farm3D.Editor.MainSceneBuilder.BuildForBatch',
    '-logFile', $log
)

$p = Start-Process -FilePath $unity -ArgumentList $unityArgs -NoNewWindow -PassThru -Wait
"EXIT=$($p.ExitCode)" | Out-File -FilePath $exitFile -Encoding utf8
Write-Output "Build done, exit=$($p.ExitCode)"
