# Installs the program, updates it to the next build and removes it, for real. Only for a disposable Windows.
# Nothing is stopped except what this script started.
# -Rest also watches the memory for so many minutes.
param([string]$SetupPath, [string]$NextSetup, [int]$Rest = 0)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
if (-not $SetupPath) { $SetupPath = "$root\dist\*-setup.exe" }
if (-not $NextSetup) { $NextSetup = "$root\dist\next\*-setup.exe" }
$setup = (Get-Item $SetupPath).FullName
$next = (Get-Item $NextSetup).FullName
function Get-Version($file) { [IO.Path]::GetFileName($file) -replace '^BusyPhysalis-(.+)-win-x64-setup\.exe$', '$1' }
if ((Get-Version $setup) -eq (Get-Version $next)) { throw 'Two different builds are required' }
if (Test-Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\{B7D9F0A4-52C6-4E1B-8C35-2F64A91D7E08}_is1') { throw 'The program is installed on this computer. The test would replace it.' }
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
if (Get-ItemProperty $runKey -Name LockBlock -ErrorAction SilentlyContinue) { throw 'Autostart is already taken.' }
$work = Join-Path ([IO.Path]::GetTempPath()) ('busy-physalis-' + [guid]::NewGuid().ToString('N'))
$app = Join-Path $work ((-join [char[]](0x41F, 0x440, 0x43E, 0x432, 0x435, 0x440, 0x43A, 0x430)) + ' 1') # A Russian name with a space.
$exe = "$app\app\LockBlock.exe"
$snapshot = "$work\running.txt"
$menu = [Environment]::GetFolderPath('Programs')
$names = 'Busy Physalis', (-join [char[]](0x424, 0x438, 0x437, 0x430, 0x43B, 0x438, 0x441)) # The language of Windows decides.
$oldData = $env:LOCALAPPDATA
$env:LOCALAPPDATA = "$work\data"
$demoData = "$env:LOCALAPPDATA\LockBlock\demo"
$window = $worker = $helper = $null
Add-Type 'using System; using System.Runtime.InteropServices; public static class Hang {
    [DllImport("ntdll.dll")] public static extern int NtSuspendProcess(IntPtr process);
    [DllImport("ntdll.dll")] public static extern int NtResumeProcess(IntPtr process); }'
# With the UTF-8 code page Windows PowerShell starts the input of every program with a byte order mark.
[Console]::InputEncoding = New-Object Text.UTF8Encoding($false)

function Check($Condition, $What) { if (-not $Condition) { throw "FAILED: $What" }; Write-Host "ok  $What" }
function Run($File, $Arguments) {
    # Not -Wait: it would also wait for the program that the installer starts.
    $process = Start-Process $File -ArgumentList $Arguments -PassThru
    $null = $process.Handle # Without it the exit code is lost.
    if (-not $process.WaitForExit(180000)) { throw "$File does not finish" }
    $process.ExitCode
}
function Install($File, $More = @()) { Run $File (@('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/SP-', "/LOG=`"$work\setup.log`"", "/DIR=`"$app`"") + $More) }
function Guard($More = @()) {
    Run 'powershell.exe' (@('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$app\installer\processes.ps1`"", '-Root', "`"$app`"", '-Snapshot', "`"$snapshot`"") + $More)
}
function Wait-Window($Process, $What) {
    foreach ($i in 1..80) { $Process.Refresh(); if ($Process.HasExited -or $Process.MainWindowHandle -ne [IntPtr]::Zero) { break }; Start-Sleep -Milliseconds 500 }
    Check (-not $Process.HasExited -and $Process.MainWindowHandle -ne [IntPtr]::Zero) $What
}
# As the cross does. The hint near the clock is a window too, so it gets time to go away.
function Hide-Window($Process) {
    Start-Sleep 3
    $Process.Refresh()
    [void]$Process.CloseMainWindow()
    foreach ($i in 1..20) { Start-Sleep -Milliseconds 500; $Process.Refresh(); if ($Process.HasExited -or $Process.MainWindowHandle -eq [IntPtr]::Zero) { break } }
    Check (-not $Process.HasExited -and $Process.MainWindowHandle -eq [IntPtr]::Zero) 'the cross only hides the window'
}
# Nobody touches the program and its window is hidden: less than 1 % of one core.
function Measure-Rest($Process) {
    Start-Sleep 20 # The first look for a new version is over.
    $Process.Refresh()
    $before = $Process.TotalProcessorTime.TotalMilliseconds
    $clock = [Diagnostics.Stopwatch]::StartNew()
    Start-Sleep 60
    $Process.Refresh()
    $spent = $Process.TotalProcessorTime.TotalMilliseconds - $before
    $share = 100 * $spent / $clock.Elapsed.TotalMilliseconds
    Write-Host ('at rest for a minute: {0:0} ms of the processor, {1:0.000} % of one core' -f $spent, $share)
    Check ($share -lt 1) 'at rest it takes less than 1 % of one core'
    if (-not $Rest) { return }
    $first = $Process.PrivateMemorySize64
    foreach ($minute in 0..$Rest) {
        if ($minute) { Start-Sleep 60; $Process.Refresh() }
        Write-Host ('minute {0}: private {1:0.0} MB, working set {2:0.0} MB' -f $minute, ($Process.PrivateMemorySize64 / 1MB), ($Process.WorkingSet64 / 1MB))
    }
    $growth = 100 * ($Process.PrivateMemorySize64 - $first) / $first
    Write-Host ('growth of private memory: {0:0.0} %' -f $growth)
    Check ($growth -le 10) 'the memory does not grow'
}
# Closing the window only hides it: the program lives near the clock.
function Leave($Process, $What) {
    $leave = [Threading.EventWaitHandle]::OpenExisting("Local\LockBlock.Exit.$($Process.Id)")
    [void]$leave.Set()
    $leave.Dispose()
    Check ($Process.WaitForExit(15000)) $What
}
function Start-Physalis { $process = Start-Process $exe '--demo' -PassThru; $null = $process.Handle; Wait-Window $process 'the program is on the screen'; $process }
# Needs administrator rights, as on the build server.
function Requests { $all = powercfg /requests | Out-String; if ($LASTEXITCODE) { throw 'powercfg did not answer' }; $all }
# As the button in the updates window does, without downloading. The program is asked to leave by the caller.
function Start-Worker($File, $Parent) {
    $start = New-Object Diagnostics.ProcessStartInfo "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe"
    $start.Arguments = "-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File `"$app\installer\update.ps1`""
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $start.RedirectStandardInput = $start.RedirectStandardOutput = $true
    $values = @{ FILE = $File; HASH = (Get-FileHash -LiteralPath $File -Algorithm SHA256).Hash; ROOT = $app; PARENT = "$($Parent.Id)"; PARENT_EXE = $exe
        RECEIPT = $receipt; TAG = "v$(Get-Version $next)"; DEMO = '1'; EXTRA = "/PROGRESS=`"$work\progress.txt`" /LOG=`"$([IO.Path]::ChangeExtension($receipt, '.log'))`"" }
    foreach ($name in $values.Keys) { $start.EnvironmentVariables["APP_UPDATE_$name"] = $values[$name] }
    $script:worker = [Diagnostics.Process]::Start($start)
    Check ((Read-Worker) -eq 'READY') 'the updater has checked the installer'
    $worker.StandardInput.WriteLine('GO')
    Check ((Read-Worker) -eq 'GO') 'the updater remembers what it is doing'
    $worker.StandardInput.WriteLine('EXIT')
    $worker.StandardInput.Close()
}
# The program that was started by somebody else, with these words in its command line.
function Wait-Program($Words, $Old) {
    foreach ($i in 1..80) {
        $found = Get-CimInstance Win32_Process -Filter "Name='LockBlock.exe'" | Where-Object { $_.ExecutablePath -eq $exe -and $_.ProcessId -ne $Old -and $_.CommandLine -match $Words } | Select-Object -First 1
        if ($found) { break }
        Start-Sleep -Milliseconds 500
    }
    Check $found "it is started with $Words"
    $process = Get-Process -Id $found.ProcessId
    $null = $process.Handle
    $process
}
function Read-Worker { $line = $worker.StandardOutput.ReadLineAsync(); if (-not $line.Wait(60000)) { throw 'The updater did not answer' }; $line.Result }

[void](New-Item "$demoData\updates" -ItemType Directory -Force)
try {
    Check ((Install $setup '/TASKS=autostart') -eq 0) 'installs silently'
    Check ((Get-Item $exe).VersionInfo.ProductVersion.StartsWith((Get-Version $setup))) 'the version is right'
    Check ((Get-ItemProperty $runKey).LockBlock -eq "`"$exe`"") 'it will start together with Windows'
    Check (Test-Path "$app\app\licenses\Onest-OFL.txt") 'the licence of the font is there'

    # The work itself: Windows says who keeps the screen on. The first start has no window, only the icon and a hint.
    $window = Start-Process $exe -PassThru
    $null = $window.Handle
    foreach ($i in 1..40) { if ((Requests) -match 'LockBlock\.exe') { break }; Start-Sleep -Milliseconds 500 }
    Check ((Requests) -match 'LockBlock\.exe') 'Windows is asked to keep the screen on'
    $again = Start-Process $exe -PassThru
    $null = $again.Handle
    Check ($again.WaitForExit(15000)) 'a second start does not stay'
    Wait-Window $window 'and shows the window of the first'
    Hide-Window $window
    Check ((Requests) -match 'LockBlock\.exe') 'and the screen is still kept on'
    [void](Start-Process $exe -PassThru).WaitForExit(15000)
    Wait-Window $window 'the hidden window comes back'
    Hide-Window $window
    Measure-Rest $window
    Check ((Requests) -match 'LockBlock\.exe') 'and protection is still on'
    Check (Test-Path "$env:LOCALAPPDATA\LockBlock\settings.json") 'settings are outside the program'
    $journal = Get-Content "$env:LOCALAPPDATA\LockBlock\events.jsonl" -Raw -Encoding UTF8
    $journal | Out-Host
    Check ($journal -match 'protection_on' -and $journal -notmatch 'crash') 'the journal knows about it'
    foreach ($line in 'start', 'state', 'place', 'ready') { Check ($journal -match "`"operation`":`"$line`"") "the journal has $line" }
    Check ($journal -notmatch [regex]::Escape($env:USERNAME) -and $journal -notmatch [regex]::Escape($env:COMPUTERNAME) -and $journal -notmatch '[A-Z]:\\') 'and no names or paths'
    Leave $window 'it leaves when the installer asks'
    Check ((Requests) -notmatch 'LockBlock\.exe') 'and the screen may go dark again'
    Check ((Get-Content "$env:LOCALAPPDATA\LockBlock\events.jsonl" -Raw) -match '"why":"installer"') 'the journal has the exit'

    # The first copy hangs: the second one does not keep silent.
    $window = Start-Process $exe -PassThru
    $null = $window.Handle
    foreach ($i in 1..40) { if ((Requests) -match 'LockBlock\.exe') { break }; Start-Sleep -Milliseconds 500 }
    [void][Hang]::NtSuspendProcess($window.Handle)
    $helper = Start-Process $exe -PassThru
    $null = $helper.Handle
    Wait-Window $helper 'the second copy tells that the first one does not answer'
    Check ((Requests) -match 'LockBlock\.exe') 'and the first one still keeps the screen on'
    Leave $helper 'the window of help leaves'
    [void][Hang]::NtResumeProcess($window.Handle)
    Leave $window 'and the first one works again'
    $journal = Get-Content "$env:LOCALAPPDATA\LockBlock\events.jsonl" -Raw -Encoding UTF8
    Check ($journal -match 'NotResponding') 'the journal knows about it'

    # A thing of another kind has the name the program needs: it cannot start.
    $taken = New-Object Threading.EventWaitHandle $false, 'AutoReset', 'Local\LockBlock.SingleInstance'
    $broken = Start-Process $exe -PassThru
    $helper = Wait-Program '--rescue' $broken.Id
    Wait-Window $helper 'after a failure there is a window of help'
    Check ($broken.WaitForExit(60000)) 'the failed copy is gone'
    Check ((Requests) -notmatch 'LockBlock\.exe') 'after a failure nobody keeps the screen on'
    $taken.Dispose()
    Leave $helper 'the window of help leaves'
    $journal = Get-Content "$env:LOCALAPPDATA\LockBlock\events.jsonl" -Raw -Encoding UTF8
    Check ($journal -match '"operation":"crash".*WaitHandleCannotBeOpenedException') 'the failure is in the journal'
    $helper = $null

    '{"ShowHint":false,"Pair":"berry"}' | Set-Content "$demoData\settings.json" -Encoding ASCII
    'old' | Set-Content "$app\app\old-module.dll"
    $window = Start-Physalis
    Check ((Install $next) -ne 0) 'a silent update refuses while the program runs'
    Check (-not $window.HasExited -and (Test-Path "$app\app\old-module.dll")) 'and changes nothing'
    Check ((Guard) -eq 64) 'the running program is found'
    $seen = Get-Content $snapshot -Encoding UTF8
    [IO.File]::WriteAllLines($snapshot, [string[]]@('something else'))
    Check ((Guard '-Stop') -eq 64 -and -not $window.HasExited) 'nothing is stopped when the list has changed'
    [IO.File]::WriteAllLines($snapshot, [string[]]@($seen))
    Check ((Guard '-Stop') -eq 0 -and $window.WaitForExit(1000) -and $window.ExitCode -eq 0) 'after consent the program leaves by itself'

    $window = Start-Physalis
    $file = "$work\update.exe"
    $digest = [Security.Cryptography.SHA256]::Create()
    $id = [BitConverter]::ToString($digest.ComputeHash([Text.Encoding]::UTF8.GetBytes($app.ToUpperInvariant()))).Replace('-', '')
    $receipt = "$demoData\updates\result-$id.txt"

    # Something that is no installer and fails: the old program opens again and says so.
    Copy-Item "$env:SystemRoot\System32\where.exe" $file
    Start-Worker $file $window
    $oldId = $window.Id
    Leave $window 'the program leaves'
    $window = Wait-Program '--demo' $oldId
    Wait-Window $window 'after a failed update the program opens again'
    Check ((Get-Item $exe).VersionInfo.ProductVersion.StartsWith((Get-Version $setup))) 'it is the same build'
    Check ((Get-Content "$demoData\events.jsonl" -Raw) -match '"failed","operation":"update_install".*"type":"Install"') 'the journal knows why'
    Check ($worker.WaitForExit(30000)) 'the updater is gone'

    Copy-Item -LiteralPath $next -Destination $file -Force
    Start-Worker $file $window
    Start-Sleep 1
    Check (-not $worker.HasExited -and (Test-Path "$app\app\old-module.dll")) 'it waits for the program to leave'
    $oldId = $window.Id
    Leave $window 'the program leaves'
    foreach ($i in 1..1800) { # The installer of the update is not seen.
        if ($worker.HasExited) { break }
        if (Get-Process | Where-Object { $_.ProcessName -like 'update*' -and $_.MainWindowHandle -ne [IntPtr]::Zero }) { throw 'FAILED: the installer has a window' }
        Start-Sleep -Milliseconds 100
    }
    Check $worker.HasExited 'the update finishes and its installer is not seen'
    Check ((Get-Content "$work\progress.txt" -Raw) -eq '100') 'the installer has told how much is done'
    $window = Wait-Program '--updated --demo' $oldId
    Wait-Window $window 'and it is on the screen'
    Check ((Get-Item $exe).VersionInfo.ProductVersion.StartsWith((Get-Version $next))) 'it is the next build'
    Check (-not (Test-Path -LiteralPath $receipt)) 'it has read how the update ended'
    Check (-not (Test-Path "$app\app\old-module.dll")) 'files of the old version are gone'
    $links = @($names | ForEach-Object { "$menu\$_" } | Where-Object { Test-Path $_ } | Get-ChildItem -Filter *.lnk)
    Check ($links.Count -eq 1) 'there is one shortcut'
    Check ((Get-Content "$demoData\settings.json" -Raw) -match '"Pair":\s*"berry"') 'settings are kept'
    Check ((Get-ItemProperty $runKey).LockBlock -eq "`"$exe`"") 'the choice about Windows start is kept'

    # This build has a number, so it looks for updates by itself. The stand works beside another copy and does not touch the screen.
    $stand = "$work\stand"
    [void](New-Item $stand -ItemType Directory)
    '{"power_agrees":false,"power_ms":300,"updates":"new","updates_ms":300}' | Set-Content "$stand\stand.json" -Encoding ASCII
    $helper = Start-Process $exe "--stand `"$stand`"" -PassThru
    $null = $helper.Handle
    foreach ($i in 1..80) { if ((Get-Content "$stand\events.jsonl" -Raw -ErrorAction SilentlyContinue) -match 'update_answer') { break }; Start-Sleep -Milliseconds 500 }
    $journal = Get-Content "$stand\events.jsonl" -Raw -Encoding UTF8
    $journal | Out-Host
    Check ($journal -match 'Refused' -and $journal -match '"state":"Available"') 'the stand plays Windows and GitHub'
    Check (-not $window.HasExited) 'and does not disturb the other copy'
    Leave $window 'it leaves'
    Check ((Requests) -notmatch 'LockBlock\.exe') 'and asks Windows for nothing'
    Leave $helper 'the stand leaves'
    $helper = $null

    Check ((Run "$app\unins000.exe" @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART')) -eq 0) 'uninstalls'
    foreach ($i in 1..40) { if (-not (Test-Path $app)) { break }; Start-Sleep -Milliseconds 500 }
    Check (-not (Test-Path $exe)) 'the files are gone'
    Check (-not (Get-ItemProperty $runKey -Name LockBlock -ErrorAction SilentlyContinue)) 'Windows does not start it any more'
    Check (-not ($names | Where-Object { Test-Path "$menu\$_" })) 'the shortcuts are gone'
    Check (Test-Path "$demoData\settings.json") 'settings stay'
}
catch {
    Get-Content "$work\setup.log" -Tail 40 -ErrorAction SilentlyContinue | Out-Host
    Get-Content "$env:LOCALAPPDATA\LockBlock\events.jsonl" -Tail 10 -ErrorAction SilentlyContinue | Out-Host
    Get-Content "$demoData\events.jsonl" -Tail 10 -ErrorAction SilentlyContinue | Out-Host
    throw
}
finally {
    if ($worker -and -not $worker.HasExited) { try { $worker.StandardInput.Close() } catch { } }
    foreach ($process in $window, $helper) { if ($process -and -not $process.HasExited) { $process.Kill() } }
    $env:LOCALAPPDATA = $oldData
}
