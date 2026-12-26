$projects = @{
    Playwright = "tests/Checkout.Playwright.Tests/Checkout.Playwright.Tests.csproj"
    Selenium = "tests/Checkout.Selenium.Tests/Checkout.Selenium.Tests.csproj"
}

$resultsDirectory = Join-Path (Get-Location).Path `
    "tests/Checkout.Playwright.Tests/bin/ComparisonResults/$(Get-Date -Format yyyyMMdd-HHmmss)"

New-Item -ItemType Directory -Path $resultsDirectory |
    Out-Null

$results = foreach ($round in 1..5) {

    $order = if ($round % 2 -eq 1) {
        @("Playwright", "Selenium")
    } else {
        @("Selenium", "Playwright")
    }

    foreach ($framework in $order) {

        Write-Host "`nRound $round - $framework"

        $trxName = "$framework-$round.trx"

        $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()

        dotnet test $projects[$framework] `
            --no-build `
            --no-restore `
            --filter "Category=BrowserComparison" `
            --results-directory $resultsDirectory `
            --logger "trx;LogFileName=$trxName" |
            Out-Host

        $exitCode = $LASTEXITCODE

        $stopwatch.Stop()

        if ($exitCode -ne 0) {
            throw "$framework failed in round $round."
        }

        $trxPath = Join-Path $resultsDirectory $trxName

        [xml]$report = Get-Content $trxPath -Raw

        $tests = @(
            $report.SelectNodes(
                "//*[local-name()='UnitTestResult']"
            )
        )

        $passed = @(
            $tests | Where-Object { $_.outcome -eq "Passed" }
        ).Count

        if ($tests.Count -ne 4 -or $passed -ne 4) {
            throw "Expected exactly four passing tests."
        }

        $testSeconds = 0.0

        foreach ($test in $tests) {
            $testSeconds += [TimeSpan]::Parse(
                $test.duration,
                [System.Globalization.CultureInfo]::InvariantCulture
            ).TotalSeconds
        }

        [PSCustomObject]@{
            Round = $round
            Framework = $framework
            Passed = $passed
            WallSeconds = [Math]::Round(
                $stopwatch.Elapsed.TotalSeconds, 3
            )
            TestSeconds = [Math]::Round($testSeconds, 3)
        }
    }
}

$results | Format-Table -AutoSize

$csvPath = Join-Path $resultsDirectory "comparison-results.csv"

$results | Export-Csv $csvPath -NoTypeInformation

Write-Host "`nAverage execution time:"

$results |
    Group-Object Framework |
    ForEach-Object {
        [PSCustomObject]@{
            Framework = $_.Name
            AverageWallSeconds = [Math]::Round(
                ($_.Group | Measure-Object WallSeconds -Average).Average,
                3
            )
            AverageTestSeconds = [Math]::Round(
                ($_.Group | Measure-Object TestSeconds -Average).Average,
                3
            )
        }
    } |
    Format-Table -AutoSize

Write-Host "`nResults saved to: $csvPath"