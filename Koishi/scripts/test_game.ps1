<#
.SYNOPSIS
    Les tests en jeu sous Windows, dans une copie isolée du jeu, sans Steam et sans fenêtre. Les suites sont celles de test_game.sh.
.PARAMETER Root
    Dossier de travail. game\ y est une copie du jeu (liens acceptés) dont le dossier mods n'appartient qu'à ces tests.
.PARAMETER Suites
    Seulement celles dont le nom commence ainsi. Toutes par défaut.
.PARAMETER Jobs
    Nombre de jeux à la fois : chacun prend environ 2 Go de mémoire.
.PARAMETER Window
    Avec un vrai rendu, pour les captures de la suite visuals.
#>
param([string]$Root = 'D:\sts2-test\koishi', [string[]]$Suites = @(), [int]$Jobs = 2, [switch]$Window)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$repo = Split-Path $PSScriptRoot -Parent
$game = "$Root\game"; $runs = "$Root\runs"
if (-not (Test-Path "$game\SlayTheSpire2.exe")) { throw "Pas de copie isolée du jeu dans $game." }
$data = "-p:Sts2Data=$game\data_sts2_windows_x86_64"
(Get-Process -Id $PID).PriorityClass = 'Idle'   # Les compilations en héritent.

function Invoke-Dotnet { dotnet @args; if ($LASTEXITCODE) { throw "dotnet $args" } }
$quiet = '-c', 'Release', '-v', 'q', '-clp:NoSummary', '-nodeReuse:false'
Invoke-Dotnet build "$repo\mod\Koishi.csproj" @quiet $data
Invoke-Dotnet build "$repo\tools\PckBuilder" @quiet
Invoke-Dotnet build "$repo\tests\GameTests\KoishiTest.csproj" @quiet $data
New-Item -ItemType Directory -Force "$game\mods\KoishiKomeiji", "$game\mods\KoishiTest", $runs | Out-Null
Copy-Item "$repo\mod\bin\Release\KoishiKomeiji.dll", "$repo\mod\KoishiKomeiji.json" "$game\mods\KoishiKomeiji"
Invoke-Dotnet "$repo\tools\PckBuilder\bin\Release\PckBuilder.dll" "$repo\mod\pck" "$game\mods\KoishiKomeiji\KoishiKomeiji.pck"
Copy-Item "$repo\tests\GameTests\.godot\mono\temp\bin\Release\KoishiTest.dll", "$repo\tests\GameTests\KoishiTest.json" "$game\mods\KoishiTest"
python -X utf8 "$repo\tests\multiplayer.py" "$Root\scenarios"
if ($LASTEXITCODE) { throw 'multiplayer.py' }

$settings = '{"schema_version":8,"language":"eng","fullscreen":false,"skip_intro_logo":true,"seen_ea_disclaimer":true,"volume_master":0,"mod_settings":{"mods_enabled":true,"mod_list":[]}}'
function Start-Game([string]$run, [string]$player, [string]$spec, [string[]]$more) {
    $profile = "$run\$player\SlayTheSpire2\default\1"
    New-Item -ItemType Directory -Force $profile | Out-Null
    Set-Content "$profile\settings.save" $settings
    $mode = $Window ? @('--resolution', '1920x1080') : @('--headless')
    $process = Start-Process "$game\SlayTheSpire2.exe" -ArgumentList ($mode + @('--audio-driver', 'Dummy', '--force-steam=off') + $more) `
        -WorkingDirectory $game -PassThru -WindowStyle Hidden `
        -RedirectStandardOutput "$run\stdout$player.log" -RedirectStandardError "$run\stderr$player.log" `
        -Environment @{ APPDATA = "$run\$player"; KOISHI_TEST = $spec; KOISHI_TEST_OUT = "$run\results$player.txt" }
    $process.PriorityClass = 'Idle'
    $process
}

$Suites = @($Suites | ForEach-Object { $_ -split ',' })   # pwsh -File donne la liste en un seul texte.
$waiting = [Collections.Generic.Queue[object]]::new()
foreach ($line in Select-String -Path "$PSScriptRoot\test_game.sh" -Pattern '^  "(\S+)\s+(\S+)\s+\D*(\d+)\}?"$') {
    $name, $spec, $limit = $line.Matches[0].Groups[1..3].Value
    if (-not $Suites -or ($Suites | Where-Object { $name.StartsWith($_) })) { $waiting.Enqueue(@{ Name = $name; Spec = $spec; Limit = [int]$limit }) }
}
if (-not $waiting.Count) { throw 'Aucune suite de ce nom.' }

$running = @(); $failed = $false; $port = 34000
while ($waiting.Count -or $running) {
    while ($waiting.Count -and $running.Count -lt $Jobs) {
        $suite = $waiting.Dequeue()
        $run = "$runs\$($suite.Name)"
        if (Test-Path $run) { Remove-Item $run -Recurse -Force }
        New-Item -ItemType Directory $run | Out-Null
        $suite.Run = $run; $suite.End = (Get-Date).AddSeconds($suite.Limit)
        $suite.Games = if ($suite.Spec -eq 'multi') {
            $port++
            foreach ($player in 'host', 'client1') {
                Start-Game $run $player $suite.Spec @("--scenario=$Root\scenarios\$($suite.Name).txt", "--mp-peer=$player", "--mp-port=$port",
                    "--mp-sync=$run\sync", '--seed=KOISHIMP', '--fast-mode=Instant', "--log-file=$run\$player.log")
            }
        } else { Start-Game $run '' $suite.Spec @() }
        $running += $suite
    }
    Start-Sleep 1
    foreach ($suite in @($running)) {
        $name = $suite.Name; $run = $suite.Run; $over = (Get-Date) -gt $suite.End
        $alive = @($suite.Games | Where-Object { -not $_.HasExited }).Count
        $lines = @(Get-Content "$run\results.txt" -ErrorAction Ignore)
        if ($suite.Spec -eq 'multi') {
            $logs = foreach ($player in 'host', 'client1') { , @(Get-Content "$run\$player.log" -ErrorAction Ignore) }
            $verdicts = @($logs | ForEach-Object { $_ -match 'Scenario (completed|failed)' })
            if ($verdicts.Count -lt 2 -and $alive -and -not $over) { continue }
            $passed = @($logs[0] -match 'in sync at').Count
            $bad = @($verdicts -match 'failed'); if (@($verdicts -match 'completed successfully').Count -lt 2 -and -not $bad) { $bad = @('FAIL interrompu') }
        } elseif ($suite.Spec -like 'autoslay*') {
            $log = @(Get-Content "$run\results.txt.autoslay" -ErrorAction Ignore)
            $verdict = @($log -match 'Run completed successfully|Run failed')
            if (-not $verdict -and $alive -and -not $over) { continue }
            $passed = @($log -match 'Entering ').Count
            $bad = if ($verdict -match 'completed successfully') { @() } else { @("FAIL $($verdict + 'interrompu' | Select-Object -First 1) ; $(@($log)[-1])") }
        } else {
            if (-not ($lines -match '^DONE') -and $alive -and -not $over) { continue }
            $passed = @($lines -match '^PASS').Count
            $bad = @($lines -match '^FAIL'); if (-not ($lines -match '^DONE')) { $bad += 'FAIL interrompu' }
        }
        $suite.Games | Where-Object { -not $_.HasExited } | ForEach-Object { $_.Kill($true) }
        # Les exceptions levées dans un rappel de Godot ne passent pas par le journal du jeu.
        $bad = @($bad) + @(Get-Content "$run\std*.log" -ErrorAction Ignore | Select-String '^(ERROR: |SCRIPT ERROR: |\[ERROR\] )[A-Za-z.]+Exception' |
            ForEach-Object { 'FAIL exception : ' + $_.Line } | Select-Object -Unique)
        $running = @($running | Where-Object { $_ -ne $suite })
        '{0,-15} {1,4} réussis {2,3} échecs' -f $name, $passed, $bad.Count
        $bad | Select-Object -First 25 | ForEach-Object { '    ' + $_.Substring(0, [Math]::Min(500, $_.Length)) }
        if ($bad) { $failed = $true }
    }
}
exit [int]$failed
