<#
.SYNOPSIS
  Starts the site under IIS Express and walks the main flows: dashboard, order list,
  enter an order, approve it. Stops with a non-zero exit code at the first surprise.

.DESCRIPTION
  Build first:  msbuild Acme.OrderDesk.sln -restore
  Then:         ./scripts/smoke.ps1
  Against a site that is already running (numbers assume a freshly seeded database):
                ./scripts/smoke.ps1 -BaseUrl http://localhost:51842
#>
param(
    [string]$BaseUrl = "",
    [int]$Port = 5080
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version 2

$root = Split-Path -Parent $PSScriptRoot
$site = Join-Path $root "src\Acme.OrderDesk.Web"
$prefix = 'ctl00$MainContent$'
$iis = $null
$script:session = $null

function Assert-Contains([string]$text, [string]$expected, [string]$what) {
    if ($text.IndexOf($expected, [StringComparison]::Ordinal) -lt 0) {
        throw "FAILED: $what. Expected to find: $expected"
    }
    Write-Host "  ok  $what"
}

function Assert-Equal([string]$actual, [string]$expected, [string]$what) {
    if ($actual -cne $expected) {
        throw "FAILED: $what. Expected '$expected' but the page shows '$actual'"
    }
    Write-Host "  ok  $what = $expected"
}

function Assert-Matches([string]$text, [string]$pattern, [string]$what) {
    if ($text -cnotmatch $pattern) {
        throw "FAILED: $what. Nothing matches: $pattern"
    }
    Write-Host "  ok  $what"
}

# Text of a label in the main content area, for example Get-Label $html "lblTotal".
function Get-Label([string]$html, [string]$id) {
    $m = [regex]::Match($html, '(?s)<span id="MainContent_' + $id + '"[^>]*>(.*?)</span>')
    if (-not $m.Success) { throw "FAILED: label $id is not on the page" }
    return [System.Net.WebUtility]::HtmlDecode($m.Groups[1].Value)
}

# Every field a browser would post back, with its current value.
function Read-Form([string]$html) {
    $fields = @{}
    foreach ($m in [regex]::Matches($html, '<input\b[^>]*>')) {
        $tag = $m.Value
        $name = [regex]::Match($tag, '\bname="([^"]*)"').Groups[1].Value
        if ($name -eq "") { continue }
        $type = [regex]::Match($tag, '\btype="([^"]*)"').Groups[1].Value
        if ($type -eq "submit" -or $type -eq "button" -or $type -eq "image") { continue }
        if ($type -eq "checkbox" -or $type -eq "radio") {
            if ($tag -notmatch '\bchecked\b') { continue }
            if ($tag -notmatch '\bvalue="') { $fields[$name] = "on"; continue }
        }
        $value = [regex]::Match($tag, '\bvalue="([^"]*)"').Groups[1].Value
        $fields[$name] = [System.Net.WebUtility]::HtmlDecode($value)
    }
    foreach ($m in [regex]::Matches($html, '(?s)<select\b[^>]*\bname="([^"]*)"[^>]*>(.*?)</select>')) {
        $options = $m.Groups[2].Value
        $chosen = [regex]::Match($options, '<option\b[^>]*\bselected="selected"[^>]*\bvalue="([^"]*)"')
        if (-not $chosen.Success) { $chosen = [regex]::Match($options, '<option\b[^>]*\bvalue="([^"]*)"') }
        $fields[$m.Groups[1].Value] = [System.Net.WebUtility]::HtmlDecode($chosen.Groups[1].Value)
    }
    foreach ($m in [regex]::Matches($html, '(?s)<textarea\b[^>]*\bname="([^"]*)"[^>]*>(.*?)</textarea>')) {
        $fields[$m.Groups[1].Value] = [System.Net.WebUtility]::HtmlDecode($m.Groups[2].Value.Trim())
    }
    return $fields
}

function Get-Page([string]$path) {
    if ($null -eq $script:session) {
        $response = Invoke-WebRequest -Uri "$BaseUrl/$path" -UseBasicParsing -SessionVariable created
        $script:session = $created
    }
    else {
        $response = Invoke-WebRequest -Uri "$BaseUrl/$path" -UseBasicParsing -WebSession $script:session
    }
    return $response.Content
}

# Posts the page back the way a browser does: every current field, the changes in $set,
# and either the button that was clicked or the control that raised an automatic postback.
function Send-PostBack([string]$path, [string]$html, [hashtable]$set, [string]$button, [string]$eventTarget) {
    $form = Read-Form $html
    foreach ($key in $set.Keys) { $form[$prefix + $key] = $set[$key] }
    if ($button -ne "") { $form[$prefix + $button] = "x" }
    if ($eventTarget -ne "") { $form["__EVENTTARGET"] = $prefix + $eventTarget }
    $response = Invoke-WebRequest -Uri "$BaseUrl/$path" -Method Post -Body $form -UseBasicParsing -WebSession $script:session
    return $response
}

try {
    if ($BaseUrl -eq "") {
        $exe = Join-Path $env:ProgramFiles "IIS Express\iisexpress.exe"
        if (-not (Test-Path $exe)) { throw "IIS Express was not found at $exe" }
        if (-not (Test-Path (Join-Path $site "bin\Acme.OrderDesk.Web.dll"))) {
            throw "Build the solution first: msbuild Acme.OrderDesk.sln -restore"
        }

        # start from a fresh database so the numbers below are the ones the seed data gives
        Remove-Item (Join-Path $site "App_Data\orderdesk.db") -ErrorAction SilentlyContinue
        Remove-Item (Join-Path $site "App_Data\mail") -Recurse -ErrorAction SilentlyContinue
        Remove-Item (Join-Path $site "App_Data\logs") -Recurse -ErrorAction SilentlyContinue

        $logs = Join-Path $root "artifacts"
        New-Item -ItemType Directory -Force -Path $logs | Out-Null
        Write-Host "Starting IIS Express on port $Port"
        $iis = Start-Process -FilePath $exe -ArgumentList "/path:`"$site`"", "/port:$Port", "/clr:v4.0", "/systray:false" `
            -RedirectStandardOutput (Join-Path $logs "iisexpress.out.log") `
            -RedirectStandardError (Join-Path $logs "iisexpress.err.log") -PassThru
        $BaseUrl = "http://localhost:$Port"
    }

    # wait for the site to answer
    $ready = $false
    for ($i = 0; $i -lt 60 -and -not $ready; $i++) {
        try {
            Invoke-WebRequest -Uri "$BaseUrl/Default.aspx" -UseBasicParsing -TimeoutSec 30 | Out-Null
            $ready = $true
        }
        catch {
            if ($null -ne $iis -and $iis.HasExited) { throw "IIS Express exited with code $($iis.ExitCode)" }
            if ($i -eq 59) { throw "The site never answered: $($_.Exception.Message)" }
            Start-Sleep -Seconds 1
        }
    }

    Write-Host "Dashboard"
    $html = Get-Page "Default.aspx"
    Assert-Equal (Get-Label $html "lblOpenOrders") "3" "open orders"
    Assert-Equal (Get-Label $html "lblOnHold") "1" "orders on credit hold"
    Assert-Contains $html "OVER LIMIT" "credit watch flags the customer over their limit"
    Assert-Contains $html "TL-2003" "low stock lists the laser level"

    Write-Host "Order list"
    $html = Get-Page "Orders.aspx"
    Assert-Equal (Get-Label $html "lblCount") '7 order(s), $2,402.75 not yet shipped' "order count and open value"
    Assert-Contains $html "CREDIT HOLD" "held order is flagged"
    Assert-Contains $html "STALE 6 days" "old new order is flagged stale"
    Assert-Contains $html "LATE TO SHIP" "old approved order is flagged late"
    Assert-Contains $html "Leave at loading dock B." "notes show their first line"

    $response = Send-PostBack "Orders.aspx" $html @{ txtSearch = "Oak" } "btnFilter" ""
    Assert-Equal (Get-Label $response.Content "lblCount") '1 order(s), $280.83 not yet shipped' "search by customer name"

    $response = Send-PostBack "Orders.aspx" $html @{} "btnExport" ""
    Assert-Contains ([string]$response.Headers["Content-Type"]) "text/csv" "export answers with a CSV file"

    Write-Host "Order entry"
    $html = Get-Page "OrderEntry.aspx"
    $html = (Send-PostBack "OrderEntry.aspx" $html @{ ddlCustomer = "1" } "" "ddlCustomer").Content
    Assert-Contains (Get-Label $html "lblCustomerInfo") "GOLD tier" "customer details appear"
    $form = Read-Form $html
    Assert-Equal $form[$prefix + "ddlShipState"] "TX" "ship-to state defaults to the customer's state"

    $html = (Send-PostBack "OrderEntry.aspx" $html @{ ddlProduct = "1"; txtQuantity = "20" } "btnAdd" "").Content
    Assert-Contains $html '$237.50' "line total with the quantity break"
    Assert-Equal (Get-Label $html "lblWeight") "1 line(s), shipping weight 84 lb" "shipping weight"

    $html = (Send-PostBack "OrderEntry.aspx" $html @{} "btnCalculate" "").Content
    Assert-Equal (Get-Label $html "lblMerchandise") '$237.50' "merchandise"
    Assert-Equal (Get-Label $html "lblDiscount") '$16.63' "tier discount"
    Assert-Equal (Get-Label $html "lblShipping") '$36.25' "shipping"
    Assert-Equal (Get-Label $html "lblTax") '$21.21 (8.25%)' "tax"
    Assert-Equal (Get-Label $html "lblTotal") '$278.33' "total"

    $html = (Send-PostBack "OrderEntry.aspx" $html @{ txtNotes = "Smoke test order" } "btnSubmit" "").Content
    $confirmation = Get-Label $html "lblConfirmation"
    if ($confirmation -notmatch '^Order SO-\d{6}-\d{4} saved\. Total \$278\.33\. Status: NEW\.$') {
        throw "FAILED: confirmation. The page shows '$confirmation'"
    }
    Write-Host "  ok  $confirmation"
    $detail = [regex]::Match($html, 'href="(OrderDetail\.aspx\?id=\d+)"').Groups[1].Value

    Write-Host "Order detail"
    $html = Get-Page $detail
    Assert-Equal (Get-Label $html "lblTotal") '$278.33' "saved total"
    Assert-Equal (Get-Label $html "lblStatus") "NEW" "saved status"
    $html = (Send-PostBack $detail $html @{} "btnApprove" "").Content
    Assert-Equal (Get-Label $html "lblAction") "Order approved." "a clerk can approve a new order"
    Assert-Equal (Get-Label $html "lblStatus") "APPROVED (approved by Clerk)" "status after approval"

    $html = Get-Page "OrderDetail.aspx?id=7"
    $html = (Send-PostBack "OrderDetail.aspx?id=7" $html @{} "btnApprove" "").Content
    Assert-Equal (Get-Label $html "lblAction") "Only a manager can release a credit hold." "a clerk cannot release a credit hold"

    Write-Host "Side effects"
    $html = Get-Page "Default.aspx"
    Assert-Equal (Get-Label $html "lblOpenOrders") "4" "open orders after the new order"
    if ($null -ne $iis) {
        $mail = @(Get-ChildItem (Join-Path $site "App_Data\mail") -Filter *.eml -ErrorAction SilentlyContinue)
        if ($mail.Count -lt 1) { throw "FAILED: no confirmation e-mail was written to App_Data\mail" }
        Write-Host "  ok  confirmation e-mail written ($($mail.Count) file)"

        # The log lives under App_Data\logs. Inside a request a line carries the role of whoever is
        # signed in; at start-up, before anyone is, it carries the account the site runs as.
        $logFiles = @(Get-ChildItem (Join-Path $site "App_Data\logs") -Filter *.log -ErrorAction SilentlyContinue | Sort-Object Name)
        if ($logFiles.Count -lt 1) { throw "FAILED: no log file was written to App_Data\logs" }
        $log = ($logFiles | ForEach-Object { [System.IO.File]::ReadAllText($_.FullName) }) -join ""
        $stamp = '(?m)^\d{1,2}/\d{1,2}/\d{4} \d{1,2}:\d{2} [AP]M '
        Assert-Matches $log ($stamp + '\[INFO\] ' + [regex]::Escape($env:USERNAME) + ': OrderDesk started \(database created\)\r$') "the log starts with the site's own start-up line"
        Assert-Matches $log ($stamp + '\[INFO\] Clerk: Order SO-\d{6}-\d{4} saved for customer 1: \$278\.33, NEW\r$') "the log names the clerk who saved the order"
        Assert-Matches $log ($stamp + '\[INFO\] Clerk: Order SO-\d{6}-\d{4} approved\r$') "the log names the clerk who approved it"
    }

    Write-Host ""
    Write-Host "Smoke test passed."
}
catch {
    $detail = ""
    if ($null -ne $_.ErrorDetails -and $null -ne $_.ErrorDetails.Message) { $detail = $_.ErrorDetails.Message }
    if ($detail -ne "") {
        $text = [regex]::Replace($detail, '(?s)<(style|script)\b.*?</\1>', ' ')
        $text = [System.Net.WebUtility]::HtmlDecode([regex]::Replace($text, '<[^>]+>', ' '))
        $text = [regex]::Replace($text, '\s+', ' ').Trim()
        Write-Host "Server said: $($text.Substring(0, [Math]::Min(1500, $text.Length)))"
    }
    throw
}
finally {
    if ($null -ne $iis -and -not $iis.HasExited) {
        Stop-Process -Id $iis.Id -Force -ErrorAction SilentlyContinue
    }
}
