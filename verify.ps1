param([switch]$TestsOnly, [switch]$Clip, [string]$Unity="C:/Program Files/Unity/Hub/Editor/6000.2.6f2/Editor/Unity.exe")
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
    $extra = if ($Clip) { "-raceClip" } else { "" }
    $start = [DateTime]::UtcNow
    Invoke-RaceProcess "$out/player/Race.exe" "$extra -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -raceCapture `"$out/frame.png`"" "player.log"
    $shots = @("frame","frame.440","frame.650","frame.1090","frame.1261","frame.finish-18","frame.finish0","frame.finish12")
    foreach ($horse in 2..15) { $shots += "frame.winner$horse" }
    foreach ($name in $shots) {
        if ((Get-Item "$out/$name.png").LastWriteTimeUtc -lt $start) { throw "Stale capture $name" }
    }
    if ($Clip) {
        if ((Get-Item "$out/frame.clip0479.png").LastWriteTimeUtc -lt $start) { throw "Incomplete clip" }
        ffmpeg -loglevel error -y -framerate 30 -i "$out/frame.clip%04d.png" -frames:v 480 -c:v libx264 -crf 18 -pix_fmt yuv420p -movflags +faststart "$out/camera.mp4"
        if ($LASTEXITCODE -ne 0) { throw "Clip encoding failed" }
    }
}
Write-Output "$method passed"
