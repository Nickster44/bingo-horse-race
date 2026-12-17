param([switch]$TestsOnly, [string]$Unity="C:/Program Files/Unity/Hub/Editor/6000.2.6f2/Editor/Unity.exe")
$ErrorActionPreference="Stop"
$out = "$PSScriptRoot/artifacts"
New-Item -ItemType Directory -Force $out | Out-Null
function Invoke-RaceProcess($exe,$options,$log) {
    $p = Start-Process $exe -ArgumentList "$options -logFile `"$out/$log`"" -PassThru -WindowStyle Hidden
    if (!$p.WaitForExit(300000)) { throw "Timeout. See $out/$log" }
    if ($p.ExitCode -ne 0) { throw "Exit $($p.ExitCode). See $out/$log" }
}
$method = if ($TestsOnly) {"Test"} else {"Build"}
Invoke-RaceProcess $Unity "-batchmode -nographics -quit -projectPath `"$PSScriptRoot/prototype`" -executeMethod Export.$method" "build.log"
if (!(Select-String -Path "$out/build.log" -Pattern "Race tests passed" -Quiet)) { throw "Tests did not execute" }
if (!$TestsOnly) {
    $start = [DateTime]::UtcNow
    Invoke-RaceProcess "$out/player/Race.exe" "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -raceCapture `"$out/frame.png`"" "player.log"
    if ((Get-Item "$out/frame.png").LastWriteTimeUtc -lt $start) { throw "Stale capture" }
}
Write-Output "$method passed"
