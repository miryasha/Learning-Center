<#
.SYNOPSIS
  Checks that everything in this folder works, and writes the result to verification\VERIFICATION.md.

.DESCRIPTION
  Runs every check, in order, and never stops at the first failure, so one report shows everything:

    1. Tools          Node 22+, a .NET 10 SDK, Edge or Chrome, SQL Server LocalDB (only ClinicSuite needs it)
    2. Course build   builds the pages from _source (broken links, duplicate ids, unescaped code, decisions, no quizzes)
    3. Course rules   mistakes that were fixed once must not come back (see $CourseRules below)
    4. Course pages   every page opened in a headless browser; every decision, game and simulator used
    5. Each example   TimeLog (small), InventoryDesk (medium), ClinicSuite (large), one after the other:
                        build in Release (a single warning fails it), code format (the same check as CI),
                        unit, integration, architecture and DI tests,
                        the real app started and used like a person would (skipped with -Quick)

  Without LocalDB, ClinicSuite's API and UI tests are SKIPPED (not failed) and the report says how to install it.
  To use another SQL Server for them instead, set CLINICSUITE_TEST_SQL to its connection string.

  Output: verification\VERIFICATION.md (the report), verification\logs\ (full output of each step),
  verification\screenshots\<example>\ (each screen of each app, from the UI tests).
  Works in Windows PowerShell 5.1 and PowerShell 7. Run it with verify.cmd to avoid execution-policy prompts.

.PARAMETER Quick
  Skip the UI tests (they open each app on screen; about a minute in all).

.EXAMPLE
  skills\tools\verify.cmd
  skills\tools\verify.cmd -Quick
#>
param([switch]$Quick)

$ErrorActionPreference = 'Stop'
$Root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$OutDir = Join-Path $Root 'verification'
$LogDir = Join-Path $OutDir 'logs'
$ShotDir = Join-Path $OutDir 'screenshots'
$Started = Get-Date

foreach ($d in @($LogDir, $ShotDir)) {
    if (Test-Path $d) { Remove-Item -Recurse -Force $d }
    New-Item -ItemType Directory -Force $d | Out-Null
}

# Mistakes found and fixed once. Each is a regular expression that must NOT match any course page.
# When you fix a new kind of mistake, add a rule here so it cannot come back.
$CourseRules = @(
    @{ Name = 'Microsoft packages are installed with a 10.0 version'
       Pattern = 'dotnet add [^<\r\n]*package Microsoft\.(EntityFrameworkCore|Extensions)[\w.]*(?![^<\r\n]*--version)'
       Why = 'Without --version, NuGet takes 11.x, which needs .NET 11 and fails on a .NET 10 project (NU1202).' },
    @{ Name = 'dotnet-ef is installed with a 10.0 version'
       Pattern = 'dotnet tool install[^<\r\n]*dotnet-ef(?![^<\r\n]*--version)'
       Why = 'Without --version you get dotnet-ef 11.x, newer than the course''s EF Core 10.' },
    @{ Name = 'The medium app''s context is AppDbContext'
       Pattern = 'InventoryDbContext'
       Why = 'Every module and the working example call it AppDbContext.' },
    @{ Name = 'Serilog is added with builder.Services.AddSerilog'
       Pattern = 'Logging\.AddSerilog'
       Why = 'The course registers Serilog through builder.Services.AddSerilog(...) (Serilog.Extensions.Hosting).' },
    @{ Name = 'File trees show .slnx solutions'
       Pattern = 'class="nm">[^<]*\.sln<'
       Why = 'The .NET 10 SDK creates .slnx solutions. (Mentioning that older tools made .sln files is fine.)' },
    @{ Name = 'Projects target .NET 10'
       Pattern = '<TargetFramework>net[5-9]\.0|&lt;TargetFramework&gt;net[5-9]\.0'
       Why = 'The course teaches the current LTS release, .NET 10 (net10.0 / net10.0-windows).' },
    @{ Name = 'The examples keep their data under %LocalAppData%\Contoso'
       Pattern = 'LocalAppData%\\(InventoryDesk|ClinicSuite)\b'
       Why = 'AppPaths uses company\product: %LocalAppData%\Contoso\InventoryDesk, %LocalAppData%\Contoso\ClinicSuite.' }
)

# The three example apps, smallest first. Each is built, format-checked and tested on its own.
$Examples = @(
    @{ Name = 'TimeLog'; Folder = 'Examples\TimeLog'; Solution = 'TimeLog.slnx'
       ShotsVariable = 'TIMELOG_UI_SCREENSHOTS'; UiTemp = '%TEMP%\TimeLog.UiTests'; NeedsSql = $false },
    @{ Name = 'InventoryDesk'; Folder = 'Examples\InventoryDesk'; Solution = 'InventoryDesk.slnx'
       ShotsVariable = 'INVENTORYDESK_UI_SCREENSHOTS'; UiTemp = '%TEMP%\InventoryDesk.UiTests'; NeedsSql = $false },
    @{ Name = 'ClinicSuite'; Folder = 'Examples\ClinicSuite'; Solution = 'ClinicSuite.slnx'
       ShotsVariable = 'CLINICSUITE_UI_SCREENSHOTS'; UiTemp = '%TEMP%\ClinicSuite.UiTests'; NeedsSql = $true }
)
$LocalDbHelp = 'Install SQL Server Express LocalDB: Visual Studio Installer > Modify > Individual components > "SQL Server Express LocalDB", or the SQL Server Express installer > Download Media > LocalDB. Then run: sqllocaldb versions. (Or set CLINICSUITE_TEST_SQL to another SQL Server.) See Examples\ClinicSuite\README.md.'

$results = New-Object System.Collections.Generic.List[object]
$step = 0

function Hide-UserPath([string]$Text) {
    # Reports get shared: replace this computer's user folder with %USERPROFILE%.
    if (-not $Text) { return $Text }
    $p = $env:USERPROFILE
    return $Text.Replace($p, '%USERPROFILE%').Replace($p.Replace('\', '/'), '%USERPROFILE%')
}

function Add-Result([string]$Name, [string]$Status, [string]$Detail, [string]$Log, [string]$Fix, [string]$Tail, [double]$Seconds) {
    $results.Add([pscustomobject]@{
        Step = $results.Count + 1; Name = $Name; Status = $Status; Detail = (Hide-UserPath $Detail)
        Log = $Log; Fix = $Fix; Tail = (Hide-UserPath $Tail); Seconds = [math]::Round($Seconds, 1)
    })
    $color = 'Green'
    if ($Status -eq 'FAIL') { $color = 'Red' } elseif ($Status -eq 'SKIPPED') { $color = 'Yellow' }
    Write-Host ('{0,-8} {1}  {2}' -f $Status, $Name, (Hide-UserPath $Detail)) -ForegroundColor $color
}

function Invoke-Tool([string]$Exe, [string[]]$Arguments, [string]$WorkDir, [string]$LogName, [int]$TimeoutMinutes = 15) {
    $quoted = $Arguments | ForEach-Object { if ($_ -match '[\s"]') { '"' + ($_ -replace '"', '\"') + '"' } else { $_ } }
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $Exe
    $psi.Arguments = $quoted -join ' '
    $psi.WorkingDirectory = $WorkDir
    $psi.UseShellExecute = $false
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $psi.CreateNoWindow = $true
    $psi.StandardOutputEncoding = [System.Text.Encoding]::UTF8
    $psi.StandardErrorEncoding = [System.Text.Encoding]::UTF8
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    $p = [System.Diagnostics.Process]::Start($psi)
    $out = $p.StandardOutput.ReadToEndAsync()
    $err = $p.StandardError.ReadToEndAsync()
    $timedOut = -not $p.WaitForExit($TimeoutMinutes * 60000)
    if ($timedOut) { try { $p.Kill() } catch { } }
    $p.WaitForExit()
    $text = $out.Result + $err.Result
    if ($timedOut) { $text += "`n[verify] Stopped after $TimeoutMinutes minutes." }
    $logPath = Join-Path $LogDir $LogName
    [System.IO.File]::WriteAllText($logPath, (Hide-UserPath ("> $Exe $($psi.Arguments)`n`n" + $text)), (New-Object System.Text.UTF8Encoding $false))
    $code = $p.ExitCode
    if ($timedOut) { $code = -1 }
    return [pscustomobject]@{ ExitCode = $code; Output = $text; Log = "logs/$LogName"; Seconds = $watch.Elapsed.TotalSeconds }
}

function Get-Tail([string]$Text, [int]$Lines = 25) {
    $all = $Text -split "`r?`n" | Where-Object { $_.Trim() -ne '' }
    return ($all | Select-Object -Last $Lines) -join "`n"
}

function Find-DotNet10 {
    $candidates = @()
    $cmd = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($cmd) { $candidates += $cmd.Source }
    $candidates += (Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet\dotnet.exe')
    $candidates += (Join-Path $env:ProgramFiles 'dotnet\dotnet.exe')
    foreach ($c in ($candidates | Select-Object -Unique)) {
        if (-not (Test-Path $c)) { continue }
        $sdks = & $c --list-sdks 2>$null
        $ten = $sdks | Where-Object { $_ -match '^10\.' } | Select-Object -Last 1
        if ($ten) { return [pscustomobject]@{ Exe = $c; Sdk = ($ten -split ' ')[0] } }
    }
    return $null
}

Write-Host "Verifying $Root" -ForegroundColor Cyan

# ---- 1. Tools ----------------------------------------------------------------------------------------------------
$node = Get-Command node -ErrorAction SilentlyContinue
$nodeVersion = $null
if ($node) { $nodeVersion = (& $node.Source --version).Trim() }
$nodeOk = $nodeVersion -and ([int]($nodeVersion.TrimStart('v').Split('.')[0]) -ge 22)
if ($nodeOk) { Add-Result 'Node.js 22 or newer' 'PASS' $nodeVersion '' '' '' 0 }
else { Add-Result 'Node.js 22 or newer' 'FAIL' "found: $nodeVersion" '' 'Install it: winget install OpenJS.NodeJS.LTS (then open a new terminal).' '' 0 }

$dotnet = Find-DotNet10
if ($dotnet) {
    Add-Result '.NET 10 SDK' 'PASS' "$($dotnet.Sdk) ($($dotnet.Exe))" '' '' '' 0
    $env:DOTNET_ROOT = Split-Path $dotnet.Exe
    $env:PATH = (Split-Path $dotnet.Exe) + ';' + $env:PATH
    $env:DOTNET_NOLOGO = '1'
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
}
else { Add-Result '.NET 10 SDK' 'FAIL' 'none found' '' 'Install it: winget install Microsoft.DotNet.SDK.10 (then open a new terminal).' '' 0 }

$browser = @(
    "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe",
    "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe",
    "$env:ProgramFiles\Google\Chrome\Application\chrome.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($browser) { Add-Result 'Edge or Chrome' 'PASS' (Split-Path $browser -Leaf) '' '' '' 0 }
else { Add-Result 'Edge or Chrome' 'FAIL' 'neither found' '' 'Install Microsoft Edge or Google Chrome.' '' 0 }

# SQL Server for ClinicSuite: LocalDB, or any SQL Server named in CLINICSUITE_TEST_SQL. The others do not need it.
$localDbText = 'not found'
$sqlReady = $false
if ($env:CLINICSUITE_TEST_SQL) {
    $sqlReady = $true
    $localDbText = 'CLINICSUITE_TEST_SQL is set'
    Add-Result 'SQL Server for ClinicSuite' 'PASS' 'CLINICSUITE_TEST_SQL is set: ClinicSuite tests use that server' '' '' '' 0
}
else {
    $sqlLocalDb = Get-Command SqlLocalDB -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty Source
    if (-not $sqlLocalDb) {
        $sqlLocalDb = Get-ChildItem "$env:ProgramFiles\Microsoft SQL Server\*\Tools\Binn\SqlLocalDB.exe" -ErrorAction SilentlyContinue |
            Sort-Object FullName | Select-Object -Last 1 -ExpandProperty FullName
    }
    $versions = @()
    if ($sqlLocalDb) { $versions = @(& $sqlLocalDb versions 2>$null | Where-Object { $_ -match 'Microsoft SQL Server' }) }
    if ($versions.Count -gt 0) {
        $sqlReady = $true
        $localDbText = ($versions | Select-Object -Last 1).Trim()
        Add-Result 'SQL Server LocalDB (for ClinicSuite)' 'PASS' $localDbText '' '' '' 0
    }
    else {
        Add-Result 'SQL Server LocalDB (for ClinicSuite)' 'SKIPPED' 'not installed: ClinicSuite''s API and UI tests will be skipped' '' $LocalDbHelp '' 0
    }
}

# ---- 2. Course build ---------------------------------------------------------------------------------------------
if ($nodeOk) {
    $r = Invoke-Tool $node.Source @('_source/build.mjs') $Root '01-course-build.txt'
    $summary = ($r.Output -split "`r?`n" | Where-Object { $_ -match '^Built ' } | Select-Object -Last 1)
    if ($r.ExitCode -eq 0 -and $r.Output -match 'No problems') { Add-Result 'Course: build the pages' 'PASS' $summary $r.Log '' '' $r.Seconds }
    else {
        Add-Result 'Course: build the pages' 'FAIL' 'the build reported problems' $r.Log `
            'Each line names the file under _source and the problem. Fix it in _source (never in the generated pages), then run this again. See skills/improve-the-course.' `
            (Get-Tail $r.Output) $r.Seconds
    }
}
else { Add-Result 'Course: build the pages' 'SKIPPED' 'needs Node.js' '' '' '' 0 }

# ---- 3. Course rules ---------------------------------------------------------------------------------------------
$watch = [System.Diagnostics.Stopwatch]::StartNew()
$pagesDir = Join-Path $Root '_source\pages'
$hits = @()
foreach ($rule in $CourseRules) {
    $found = Select-String -Path (Join-Path $pagesDir '*.html') -Pattern $rule.Pattern -AllMatches
    foreach ($f in $found) {
        $hits += "[$($rule.Name)] $($f.Filename):$($f.LineNumber): $($f.Line.Trim())`n    why: $($rule.Why)"
    }
}
$ruleLog = Join-Path $LogDir '02-course-rules.txt'
[System.IO.File]::WriteAllText($ruleLog, ("Rules checked: $($CourseRules.Count)`n`n" + ($hits -join "`n")), (New-Object System.Text.UTF8Encoding $false))
if ($hits.Count -eq 0) { Add-Result 'Course: known mistakes have not come back' 'PASS' "$($CourseRules.Count) rules, 0 matches" 'logs/02-course-rules.txt' '' '' $watch.Elapsed.TotalSeconds }
else {
    Add-Result 'Course: known mistakes have not come back' 'FAIL' "$($hits.Count) line(s) break a rule" 'logs/02-course-rules.txt' `
        'Each line shows the page, the line number and why the rule exists. Fix those lines in _source/pages, rebuild, run this again.' `
        ($hits -join "`n") $watch.Elapsed.TotalSeconds
}

# ---- 4. Course pages in a browser --------------------------------------------------------------------------------
if ($nodeOk -and $browser) {
    $json = Join-Path $LogDir '03-course-pages.json'
    $env:BROWSER = $browser
    $r = Invoke-Tool $node.Source @((Join-Path $PSScriptRoot 'check-course-pages.mjs'), $Root, '--json', $json) $Root '03-course-pages.txt'
    $last = ($r.Output -split "`r?`n" | Where-Object { $_ -match 'pages checked' } | Select-Object -Last 1)
    if ($r.ExitCode -eq 0) { Add-Result 'Course: every page works in a browser' 'PASS' $last $r.Log '' '' $r.Seconds }
    else {
        $bad = ($r.Output -split "`r?`n" | Where-Object { $_ -match '^FAIL|^\s{8}' }) -join "`n"
        Add-Result 'Course: every page works in a browser' 'FAIL' $last $r.Log `
            'Open the named page in a browser and press F12 (Console) to see the error. The lines under each page say which part failed.' `
            $bad $r.Seconds
    }
}
else { Add-Result 'Course: every page works in a browser' 'SKIPPED' 'needs Node.js and a browser' '' '' '' 0 }

# ---- 5. The three examples ---------------------------------------------------------------------------------------
$logNumber = 3
function New-LogName([string]$Name) {
    $script:logNumber++
    return ('{0:00}-{1}.txt' -f $script:logNumber, $Name)
}

function Get-TestCounts([string]$Output) {
    $counts = [regex]::Matches($Output, 'Failed:\s+(\d+), Passed:\s+(\d+), Skipped:\s+(\d+), Total:\s+(\d+)')
    $failed = 0; $passed = 0; $total = 0
    foreach ($c in $counts) { $failed += [int]$c.Groups[1].Value; $passed += [int]$c.Groups[2].Value; $total += [int]$c.Groups[4].Value }
    return [pscustomobject]@{ Failed = $failed; Passed = $passed; Total = $total }
}

foreach ($ex in $Examples) {
    $name = $ex.Name
    $dir = Join-Path $Root $ex.Folder
    $low = $name.ToLowerInvariant()
    if (-not $dotnet) {
        foreach ($check in @('build with zero warnings', 'code format', 'unit, integration and architecture tests', 'the real app, used end to end')) {
            Add-Result "${name}: $check" 'SKIPPED' 'needs the .NET 10 SDK' '' '' '' 0
        }
        continue
    }

    # Build. Warnings are errors on purpose (Directory.Build.props), so a single one fails it.
    $r = Invoke-Tool $dotnet.Exe @('build', $ex.Solution, '--configuration', 'Release') $dir (New-LogName "$low-build")
    $warn = 0; $errs = 0
    if ($r.Output -match '(\d+) Warning\(s\)') { $warn = [int]$Matches[1] }
    if ($r.Output -match '(\d+) Error\(s\)') { $errs = [int]$Matches[1] }
    $built = ($r.ExitCode -eq 0 -and $warn -eq 0)
    if ($built) { Add-Result "${name}: build with zero warnings" 'PASS' '0 warnings, 0 errors' $r.Log '' '' $r.Seconds }
    else {
        $lines = ($r.Output -split "`r?`n" | Where-Object { $_ -match ': (error|warning) ' } | Select-Object -Unique -First 20) -join "`n"
        if (-not $lines) { $lines = Get-Tail $r.Output }
        $fix = 'Each line is file(line,column): the problem. Warnings count as errors on purpose (Directory.Build.props). If a file is "being used by another process", close the running app first. See skills/improve-the-example.'
        Add-Result "${name}: build with zero warnings" 'FAIL' "$warn warning(s), $errs error(s)" $r.Log $fix $lines $r.Seconds
    }

    # Code format: the same check CI runs, so a pull request is not refused for it later.
    $r = Invoke-Tool $dotnet.Exe @('format', $ex.Solution, '--verify-no-changes', '--no-restore') $dir (New-LogName "$low-format")
    if ($r.ExitCode -eq 0) { Add-Result "${name}: code format" 'PASS' 'no changes needed' $r.Log '' '' $r.Seconds }
    else {
        $lines = ($r.Output -split "`r?`n" | Where-Object { $_ -match ': (error|warning) ' } | Select-Object -Unique -First 15) -join "`n"
        if (-not $lines) { $lines = Get-Tail $r.Output }
        Add-Result "${name}: code format" 'FAIL' 'some files are not formatted' $r.Log `
            "Run: dotnet format $($ex.Solution)   in $($ex.Folder). It fixes the layout itself (line endings, spaces, naming warnings it can fix); read the changes, then run this again." `
            $lines $r.Seconds
    }

    # Tests without a window: unit, integration, architecture and DI. ClinicSuite's API tests need SQL Server.
    $filter = 'Category!=UI'
    $apiTestsSkipped = $false
    if ($ex.NeedsSql -and -not $sqlReady) { $filter = 'Category!=UI&FullyQualifiedName!~ClinicSuite.Api.Tests'; $apiTestsSkipped = $true }
    $testName = "${name}: unit, integration and architecture tests"
    if (-not $built) { Add-Result $testName 'SKIPPED' 'the build failed' '' '' '' 0 }
    else {
        $r = Invoke-Tool $dotnet.Exe @('test', $ex.Solution, '--configuration', 'Release', '--no-build', '--filter', $filter) $dir (New-LogName "$low-tests")
        $c = Get-TestCounts $r.Output
        $detail = "$($c.Passed) of $($c.Total) passed"
        if ($apiTestsSkipped) { $detail += ' (API tests skipped: no SQL Server)' }
        if ($r.ExitCode -eq 0 -and $c.Failed -eq 0 -and $c.Total -gt 0) { Add-Result $testName 'PASS' $detail $r.Log '' '' $r.Seconds }
        else {
            $names = ($r.Output -split "`r?`n" | Where-Object { $_ -match '^\s+Failed \S' } | ForEach-Object { $_.Trim() }) -join "`n"
            $why = ($r.Output -split "`r?`n" | Where-Object { $_ -match 'Error Message|Assert\.|Exception|Expected|Actual' } | Select-Object -First 12) -join "`n"
            Add-Result $testName 'FAIL' $detail $r.Log `
                'Each failed test is named for the behavior that broke. Read its error message in the log. See skills/fix-a-failure.' `
                ($names + "`n" + $why).Trim() $r.Seconds
        }
    }
    if ($apiTestsSkipped) { Add-Result "${name}: API tests on SQL Server" 'SKIPPED' 'SQL Server LocalDB is not installed' '' $LocalDbHelp '' 0 }

    # The real app, driven through Windows UI Automation. Screenshots of each step go to screenshots\<example>.
    $uiName = "${name}: the real app, used end to end"
    if (-not $built) { Add-Result $uiName 'SKIPPED' 'the build failed' '' '' '' 0; continue }
    if ($Quick) { Add-Result $uiName 'SKIPPED' '-Quick was used' '' '' '' 0; continue }
    if ($ex.NeedsSql -and -not $sqlReady) { Add-Result $uiName 'SKIPPED' 'SQL Server LocalDB is not installed' '' $LocalDbHelp '' 0; continue }
    $shots = Join-Path $ShotDir $name
    New-Item -ItemType Directory -Force $shots | Out-Null
    Set-Item -Path "Env:\$($ex.ShotsVariable)" -Value $shots
    $r = Invoke-Tool $dotnet.Exe @('test', $ex.Solution, '--configuration', 'Release', '--no-build', '--filter', 'Category=UI') $dir (New-LogName "$low-ui-tests")
    Remove-Item -Path "Env:\$($ex.ShotsVariable)" -ErrorAction SilentlyContinue
    $c = Get-TestCounts $r.Output
    $detail = "$($c.Passed) of $($c.Total) passed"
    if ($r.ExitCode -eq 0 -and $c.Failed -eq 0 -and $c.Total -gt 0) { Add-Result $uiName 'PASS' $detail $r.Log '' '' $r.Seconds }
    else {
        $names = ($r.Output -split "`r?`n" | Where-Object { $_ -match '^\s+Failed \S' } | ForEach-Object { $_.Trim() }) -join "`n"
        $why = ($r.Output -split "`r?`n" | Where-Object { $_ -match 'Error Message|Assert\.|Exception|should|Screenshot|Data folder|API log|The app:' } | Select-Object -First 14) -join "`n"
        Add-Result $uiName 'FAIL' $detail $r.Log `
            "The failure message names a screenshot and the app's data folder (with its log), under $($ex.UiTemp); that folder is kept when a test fails. Do not use the computer while the UI tests run, then run this again to see whether it fails every time." `
            ($names + "`n" + $why).Trim() $r.Seconds
    }
}

# ---- The report --------------------------------------------------------------------------------------------------
$failedSteps = @($results | Where-Object { $_.Status -eq 'FAIL' })
$skipped = @($results | Where-Object { $_.Status -eq 'SKIPPED' })
$minutes = [math]::Round(((Get-Date) - $Started).TotalMinutes, 1)
$md = New-Object System.Text.StringBuilder
[void]$md.AppendLine('# Verification report')
[void]$md.AppendLine()
[void]$md.AppendLine("Made by ``skills/tools/verify.ps1`` on $($Started.ToString('yyyy-MM-dd HH:mm')) in $minutes minutes.")
[void]$md.AppendLine()
if ($failedSteps.Count -eq 0 -and $skipped.Count -eq 0) { [void]$md.AppendLine('**Result: everything works.** Every check passed.') }
elseif ($failedSteps.Count -eq 0) { [void]$md.AppendLine("**Result: everything that ran works.** $($skipped.Count) check(s) were skipped; see the table.") }
else { [void]$md.AppendLine("**Result: $($failedSteps.Count) check(s) failed.** Each failure is explained below, with what to do.") }
[void]$md.AppendLine()
[void]$md.AppendLine('| # | Check | Result | Details | Time | Full output |')
[void]$md.AppendLine('|---|---|---|---|---|---|')
foreach ($x in $results) {
    $log = ''
    if ($x.Log) { $log = "[$($x.Log)]($($x.Log))" }
    $secs = ''
    if ($x.Seconds -gt 0) { $secs = "$($x.Seconds) s" }
    [void]$md.AppendLine("| $($x.Step) | $($x.Name) | **$($x.Status)** | $(($x.Detail -replace '\|', '/')) | $secs | $log |")
}
if ($failedSteps.Count -gt 0) {
    [void]$md.AppendLine()
    [void]$md.AppendLine('## What failed, and what to do')
    foreach ($x in $failedSteps) {
        [void]$md.AppendLine()
        [void]$md.AppendLine("### $($x.Step). $($x.Name)")
        [void]$md.AppendLine()
        [void]$md.AppendLine("**What to do:** $($x.Fix)")
        if ($x.Tail) {
            [void]$md.AppendLine()
            [void]$md.AppendLine('```')
            [void]$md.AppendLine($x.Tail)
            [void]$md.AppendLine('```')
        }
    }
    [void]$md.AppendLine()
    [void]$md.AppendLine('Using an AI to fix it? Give it this file and say: *"Follow skills/fix-a-failure/SKILL.md to fix what VERIFICATION.md reports."*')
}
$shotTitleWritten = $false
foreach ($ex in $Examples) {
    $shots = @(Get-ChildItem (Join-Path $ShotDir $ex.Name) -Filter *.png -ErrorAction SilentlyContinue | Sort-Object Name)
    if ($shots.Count -eq 0) { continue }
    if (-not $shotTitleWritten) {
        [void]$md.AppendLine()
        [void]$md.AppendLine('## The apps as the UI tests saw them')
        $shotTitleWritten = $true
    }
    [void]$md.AppendLine()
    [void]$md.AppendLine("### $($ex.Name)")
    [void]$md.AppendLine()
    foreach ($s in $shots) {
        $label = ($s.BaseName -replace '^\d+-', '') -replace '-', ' '
        [void]$md.AppendLine("**$label**")
        [void]$md.AppendLine()
        [void]$md.AppendLine("![$label](screenshots/$($ex.Name)/$($s.Name))")
        [void]$md.AppendLine()
    }
}
[void]$md.AppendLine()
[void]$md.AppendLine('## This computer')
[void]$md.AppendLine()
[void]$md.AppendLine("- Windows: $([System.Environment]::OSVersion.VersionString)")
[void]$md.AppendLine("- PowerShell: $($PSVersionTable.PSVersion)")
$nodeText = 'not found'
if ($nodeVersion) { $nodeText = $nodeVersion }
[void]$md.AppendLine("- Node.js: $nodeText")
$dotnetText = 'not found'
if ($dotnet) { $dotnetText = Hide-UserPath "$($dotnet.Sdk) ($($dotnet.Exe))" }
[void]$md.AppendLine("- .NET SDK: $dotnetText")
$browserText = 'not found'
if ($browser) { $browserText = Split-Path $browser -Leaf }
[void]$md.AppendLine("- Browser: $browserText")
[void]$md.AppendLine("- SQL Server for ClinicSuite: $localDbText")

$reportPath = Join-Path $OutDir 'VERIFICATION.md'
[System.IO.File]::WriteAllText($reportPath, $md.ToString(), (New-Object System.Text.UTF8Encoding $false))
Write-Host ''
if ($failedSteps.Count -eq 0) { Write-Host "All checks passed. Report: $reportPath" -ForegroundColor Green; exit 0 }
Write-Host "$($failedSteps.Count) check(s) failed. Report: $reportPath" -ForegroundColor Red
exit 1
