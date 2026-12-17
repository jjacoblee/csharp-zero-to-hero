# Course helper for Windows. Same commands as the Makefile and scripts/course.sh.
# Usage (from the repo root, in PowerShell or cmd):   .\course <command> [module] [extra]
# Runs on Windows PowerShell 5.1 and PowerShell 7+. ASCII only on purpose.
param(
    [Parameter(Position = 0)] [string] $Command = 'help',
    [Parameter(Position = 1)] [string] $Module = '',
    [Parameter(Position = 2)] [string] $Extra = ''
)

$ErrorActionPreference = 'Stop'
Set-Location (Split-Path -Parent $PSScriptRoot)

$env:DOTNET_NOLOGO = '1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:TESTINGPLATFORM_TELEMETRY_OPTOUT = '1'

$CapstoneApi = 'capstone/src/TaskTracker.Api'
$CapstoneTests = 'capstone/tests/TaskTracker.Api.Tests'

function Fail([string] $Message) {
    Write-Host "error: $Message" -ForegroundColor Red
    exit 1
}

function Get-Modules {
    Get-ChildItem -Path 'modules' -Directory | Where-Object { $_.Name -match '^\d\d-' } | Sort-Object Name
}

# "7", "07" or "07-dependency-injection" -> modules/07-dependency-injection
function Resolve-Module([string] $Value) {
    if (-not $Value) { Fail 'which module? e.g. 07  (see: .\course list)' }
    $number = ($Value -split '-')[0]
    if ($number -notmatch '^\d+$') { Fail "module must be a number like 07, got '$Value'" }
    $prefix = '{0:d2}-' -f [int] $number
    $dir = Get-Modules | Where-Object { $_.Name.StartsWith($prefix) } | Select-Object -First 1
    if (-not $dir) { Fail "no module numbered '$Value' (see: .\course list)" }
    "modules/$($dir.Name)"
}

# Runs dotnet and exits with its exit code, so failures are visible to the caller.
function Invoke-Dotnet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

# Runs a .sql file the way SSMS does: batches separated by lines that say GO.
# Uses System.Data.SqlClient, which comes with Windows PowerShell and PowerShell 7.
function Invoke-SqlFile([string] $ConnectionString, [string] $Path) {
    Write-Host "running $Path"
    $text = [System.IO.File]::ReadAllText((Resolve-Path $Path))
    $batches = [regex]::Split($text, '(?im)^\s*GO\s*$') | Where-Object { $_.Trim() }
    $connection = New-Object System.Data.SqlClient.SqlConnection $ConnectionString
    $connection.Open()
    try {
        foreach ($batch in $batches) {
            $command = $connection.CreateCommand()
            $command.CommandText = $batch
            $command.CommandTimeout = 600
            [void] $command.ExecuteNonQuery()
        }
    }
    finally { $connection.Dispose() }
}

function Get-SqlServer {
    if ($env:COURSE_SQLSERVER) { return $env:COURSE_SQLSERVER }
    'Server=(localdb)\MSSQLLocalDB;Integrated Security=true'
}

switch ($Command) {
    'help' {
        @'
Course commands:   .\course <command> [module] [extra]

  Studying a module
    list                 list the modules
    examples 07          run the module's examples (should be green)
    test 07              run the tests against YOUR code in Exercises/
    test 07 3            only exercise 3 of that module
    solutions 07         run the same tests against the reference Solutions/
    watch 07             re-run your exercise tests every time you save
    progress             a table of how many exercise tests pass per module

  SQL Server modules (36 to 38)
    db 36                create the module's database(s) and fill them (database/setup.sql + seed.sql)
    db 36 seed           only put the tables and rows back to the start (database/seed.sql)
                         Uses LocalDB, or the server in the COURSE_SQLSERVER environment variable.

  Whole repo
    restore              restore NuGet packages
    build                build everything
    test-all             every test against your exercises (red until you finish)
    verify               every test against the reference solutions (what CI runs)
    clean                remove all build output (bin/, obj/, benchmark artifacts, local .db files)
    rebuild              clean, then build
    format               apply the .editorconfig code style
    format-check         fail if code is not formatted
    outdated             list NuGet packages with newer versions
    vulnerable           list packages with known vulnerabilities (the npm audit of .NET)
    info                 show the SDK in use

  Capstone
    run                  start the Task tracker API on http://localhost:5080
    capstone-test        run the capstone's tests

  Performance (module 15)
    bench                run the benchmarks in Release   (bench *Hex* to filter)
'@ | Write-Host
    }

    'list' {
        foreach ($dir in Get-Modules) {
            $title = (Get-Content (Join-Path $dir.FullName 'README.md') -TotalCount 1 -Encoding UTF8) -replace '^# \d+ \S+ ', ''
            Write-Host ('  {0}  {1}' -f $dir.Name.Substring(0, 2), $title)
        }
    }

    'examples'  { Invoke-Dotnet test --project (Resolve-Module $Module) --filter-namespace '*.Examples' }
    'solutions' { Invoke-Dotnet test --project (Resolve-Module $Module) '-p:UseSolutions=true' }
    'watch'     { Invoke-Dotnet watch test --project (Resolve-Module $Module) }
    'test' {
        $dir = Resolve-Module $Module
        if ($Extra) { Invoke-Dotnet test --project $dir --filter-method "*.Ex$Extra*" }
        else { Invoke-Dotnet test --project $dir }
    }

    'db' {
        $dir = Resolve-Module $Module
        if (-not (Test-Path "$dir/database/seed.sql")) { Fail "module '$Module' has no database scripts (modules 36 to 38 do)" }
        $server = Get-SqlServer
        if ($Extra -ne 'seed') { Invoke-SqlFile $server "$dir/database/setup.sql" }
        Invoke-SqlFile $server "$dir/database/seed.sql"
        Write-Host "done. Connect SSMS to the same server to look at the data." -ForegroundColor Green
    }
    'progress' {
        Write-Host 'Building...'
        & dotnet build | Out-Null
        if ($LASTEXITCODE -ne 0) { Fail "build failed: run '.\course build' to see why" }

        Write-Host ''
        Write-Host ('  {0,-36} {1}' -f 'module', 'exercise tests passing')
        $doneTotal = 0; $allTotal = 0
        foreach ($dir in Get-Modules) {
            $output = (& dotnet test --project "modules/$($dir.Name)" --no-build --filter-namespace '*.Tests' 2>&1 | Out-String)
            $total = [regex]::Match($output, '(?m)^\s*total:\s*(\d+)')
            $passed = [regex]::Match($output, '(?m)^\s*succeeded:\s*(\d+)')
            if (-not $total.Success) { Write-Host $output; Fail "could not run tests for $($dir.Name)" }
            $t = [int] $total.Groups[1].Value
            $p = 0; if ($passed.Success) { $p = [int] $passed.Groups[1].Value }
            $mark = '   '; if ($p -eq $t) { $mark = '[x]' }
            Write-Host ('  {0} {1,-32} {2,3} / {3,-3}' -f $mark, $dir.Name, $p, $t)
            $doneTotal += $p; $allTotal += $t
        }
        $percent = 0; if ($allTotal -gt 0) { $percent = [math]::Floor($doneTotal * 100 / $allTotal) }
        Write-Host ''
        Write-Host ('  {0,-36} {1,3} / {2,-3} ({3}%)' -f 'total', $doneTotal, $allTotal, $percent)
    }

    'restore'      { Invoke-Dotnet restore }
    'build'        { Invoke-Dotnet build }
    'test-all'     { Invoke-Dotnet test }
    'verify'       { Invoke-Dotnet build '-p:UseSolutions=true'; Invoke-Dotnet test --no-build '-p:UseSolutions=true' }
    'format'       { Invoke-Dotnet format }
    'format-check' { Invoke-Dotnet format --verify-no-changes }
    'outdated'     { Invoke-Dotnet list package --outdated }
    'vulnerable'   { Invoke-Dotnet list package --vulnerable --include-transitive }
    'info'         { Invoke-Dotnet --version; Invoke-Dotnet --list-sdks }

    { $_ -in 'clean', 'rebuild' } {
        # Deleting bin/ and obj/ is the reliable "clean" in .NET.
        Get-ChildItem -Path . -Recurse -Directory -Force |
            Where-Object { $_.Name -in 'bin', 'obj', 'BenchmarkDotNet.Artifacts', 'TestResults' -and $_.FullName -notmatch '[\\/]\.git[\\/]' } |
            Sort-Object { $_.FullName.Length } -Descending |
            ForEach-Object { if (Test-Path $_.FullName) { Remove-Item $_.FullName -Recurse -Force } }
        Get-ChildItem -Path . -Recurse -File -Include '*.db', '*.db-shm', '*.db-wal' |
            Where-Object { $_.FullName -notmatch '[\\/]\.git[\\/]' } | Remove-Item -Force
        Write-Host 'Clean.'
        if ($Command -eq 'rebuild') { Invoke-Dotnet build }
    }

    'run'           { Invoke-Dotnet run --project $CapstoneApi }
    'capstone-test' { Invoke-Dotnet test --project $CapstoneTests }

    'bench' {
        $filter = '*'; if ($Module) { $filter = $Module }
        Invoke-Dotnet run -c Release --project modules/15-performance/Benchmarks -- --filter $filter
    }

    default { Fail "unknown command '$Command' (try: .\course help)" }
}
