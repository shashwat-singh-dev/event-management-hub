# Checks the organiser tools: participant list, attendance, report, CSV export and the dashboards.
# Start the API first:  dotnet run --project src/EventManagement.Api --urls http://localhost:5080
# Run from the backend folder:  powershell -ExecutionPolicy Bypass -File .\scripts\smoke-test-organiser.ps1
param(
    [string]$BaseUrl = "http://localhost:5080",
    [string]$AdminEmail = "admin@example.com",
    [string]$OrganiserEmail = "organiser@example.com",
    [string]$ParticipantEmail = "participant@example.com"
)

function ConvertTo-PlainText($secure) {
    return [Runtime.InteropServices.Marshal]::PtrToStringAuto(
        [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure))
}

$adminPassword = ConvertTo-PlainText (Read-Host "Admin password (Seed:AdminPassword)" -AsSecureString)
$demoPassword = ConvertTo-PlainText (Read-Host "Demo password (Seed:DemoPassword) - press Enter if it is the same as the admin password" -AsSecureString)
if ([string]::IsNullOrEmpty($demoPassword)) { $demoPassword = $adminPassword }

function Invoke-Api {
    param([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null)

    $headers = @{}
    if ($Token) { $headers["Authorization"] = "Bearer $Token" }

    $params = @{ Method = $Method; Uri = "$BaseUrl$Path"; Headers = $headers; ContentType = "application/json"; UseBasicParsing = $true }
    if ($null -ne $Body) { $params["Body"] = ($Body | ConvertTo-Json -Depth 6) }

    try {
        $resp = Invoke-WebRequest @params
        $data = $null
        if ($resp.Content) {
            try { $data = $resp.Content | ConvertFrom-Json } catch { $data = $resp.Content }
        }
        return [pscustomobject]@{ Status = [int]$resp.StatusCode; Data = $data; Detail = "" }
    }
    catch {
        $err = $_
        $status = 0
        $detail = $err.Exception.Message
        if ($err.Exception.Response) {
            $status = [int]$err.Exception.Response.StatusCode
            $body = $null
            if ($err.ErrorDetails -and $err.ErrorDetails.Message) {
                $body = $err.ErrorDetails.Message
            }
            else {
                try {
                    $reader = New-Object System.IO.StreamReader($err.Exception.Response.GetResponseStream())
                    $body = $reader.ReadToEnd()
                } catch { }
            }
            if ($body) {
                $detail = $body
                try {
                    $parsed = $body | ConvertFrom-Json
                    if ($parsed.detail) { $detail = $parsed.detail }
                    elseif ($parsed.title) { $detail = $parsed.title }
                } catch { }
            }
        }
        return [pscustomobject]@{ Status = $status; Data = $null; Detail = $detail }
    }
}

$script:failures = 0
function Check([string]$name, [bool]$ok, $detail = "") {
    if ($ok) { Write-Host "PASS  $name" -ForegroundColor Green }
    else { Write-Host "FAIL  $name  $detail" -ForegroundColor Red; $script:failures++ }
}

function Utc([int]$days) { return (Get-Date).ToUniversalTime().AddDays($days).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'") }

# ---- reachability and logins ----
$health = Invoke-Api GET "/health"
Check "API is reachable at $BaseUrl" ($health.Status -eq 200) "status $($health.Status): $($health.Detail)"
if ($health.Status -ne 200) { Write-Host "Start the API first (see the comment at the top of this script)." -ForegroundColor Red; exit 1 }

function Get-LoginToken([string]$label, [string]$email, [string]$password) {
    $r = Invoke-Api POST "/api/auth/login" @{ email = $email; password = $password }
    Check "Login works for $label ($email)" ($r.Status -eq 200) "status $($r.Status): $($r.Detail)"
    return $r.Data.token
}

$admin = Get-LoginToken "admin" $AdminEmail $adminPassword
$org = Get-LoginToken "organiser" $OrganiserEmail $demoPassword
$part = Get-LoginToken "participant" $ParticipantEmail $demoPassword
if (-not ($admin -and $org -and $part)) { Write-Host "Cannot continue without all three logins." -ForegroundColor Red; exit 1 }

$stamp = Get-Date -Format "MMddHHmmss"
$testPassword = "Test${stamp}xY9"

function New-TestUser([string]$name, [string]$fullName = "") {
    if (-not $fullName) { $fullName = "Test $name" }
    $email = "$name$stamp@example.com"
    $r = Invoke-Api POST "/api/auth/register" @{ fullName = $fullName; email = $email; password = $testPassword }
    return [pscustomobject]@{ Email = $email; Token = $r.Data.token }
}

$categoryId = @((Invoke-Api GET "/api/categories").Data)[0].id
$createdEvents = @()

function New-TestEvent([string]$title, [int]$capacity, [bool]$publish) {
    $body = @{
        title = "$title $stamp"; description = "Organiser tools smoke test"; location = "Room C"
        categoryId = $categoryId; startTimeUtc = (Utc 10); endTimeUtc = (Utc 11)
        capacity = $capacity; waitlistEnabled = $false
    }
    $r = Invoke-Api POST "/api/events" $body $org
    $id = $r.Data.id
    if ($publish) { Invoke-Api POST "/api/events/$id/publish" $null $org | Out-Null }
    $script:createdEvents += $id
    return $id
}

# ---- set up: one event, three confirmed bookings and one cancelled booking ----
Write-Host "`n--- Setup ---"
$p1 = New-TestUser "att1"
$p2 = New-TestUser "att2"
$p3 = New-TestUser "att3" "=1+1"          # a name that looks like an Excel formula
$p4 = New-TestUser "att4"
Check "Created four test users" ($p1.Token -and $p2.Token -and $p3.Token -and $p4.Token)

$ev = New-TestEvent "Organiser Tools Test (5 seats)" 5 $true
$b1 = (Invoke-Api POST "/api/events/$ev/book" $null $p1.Token).Data.id
$b2 = (Invoke-Api POST "/api/events/$ev/book" $null $p2.Token).Data.id
$b3 = (Invoke-Api POST "/api/events/$ev/book" $null $p3.Token).Data.id
$b4 = (Invoke-Api POST "/api/events/$ev/book" $null $p4.Token).Data.id
Invoke-Api DELETE "/api/bookings/$b4" $null $p4.Token | Out-Null
Check "Created 4 bookings, then cancelled one" ($b1 -and $b2 -and $b3 -and $b4)

# ---- participant list ----
Write-Host "`n--- Participant list ---"
$r = Invoke-Api GET "/api/events/$ev/participants"
Check "Anonymous cannot see participants (401)" ($r.Status -eq 401) "got $($r.Status)"

$r = Invoke-Api GET "/api/events/$ev/participants" $null $part
Check "Participant cannot see participants (403)" ($r.Status -eq 403) "got $($r.Status)"

$r = Invoke-Api GET "/api/events/$ev/participants" $null $org
Check "Organiser sees the participant list (200)" ($r.Status -eq 200) "got $($r.Status)"
Check "List has 4 rows (3 confirmed + 1 cancelled)" ($r.Data.total -eq 4) "total $($r.Data.total)"
$row = @(@($r.Data.items) | Where-Object { $_.bookingId -eq $b1 })
Check "Rows include name and email" (($row.Count -eq 1) -and ($row[0].email -eq $p1.Email) -and ($row[0].fullName -eq "Test att1")) "email $($row[0].email)"

$r = Invoke-Api GET "/api/events/$ev/participants?status=Confirmed" $null $org
Check "Filter status=Confirmed returns 3" ($r.Data.total -eq 3) "total $($r.Data.total)"

$r = Invoke-Api GET "/api/events/$ev/participants?status=Cancelled" $null $org
Check "Filter status=Cancelled returns 1" ($r.Data.total -eq 1) "total $($r.Data.total)"

$r = Invoke-Api GET "/api/events/$ev/participants?search=att2" $null $org
Check "Search 'att2' finds exactly one person" ($r.Data.total -eq 1) "total $($r.Data.total)"

$r = Invoke-Api GET "/api/events/$ev/participants" $null $admin
Check "Super Admin can see any event's participants (200)" ($r.Status -eq 200) "got $($r.Status)"

$r = Invoke-Api GET "/api/events/999999/participants" $null $org
Check "Unknown event returns 404" ($r.Status -eq 404) "got $($r.Status)"

# ---- attendance ----
Write-Host "`n--- Attendance ---"
$mark = @{ items = @( @{ bookingId = $b1; status = "Present" }, @{ bookingId = $b2; status = "Absent" } ) }

$r = Invoke-Api PUT "/api/events/$ev/attendance" $mark $part
Check "Participant cannot mark attendance (403)" ($r.Status -eq 403) "got $($r.Status)"

$r = Invoke-Api PUT "/api/events/$ev/attendance" $mark
Check "Anonymous cannot mark attendance (401)" ($r.Status -eq 401) "got $($r.Status)"

$r = Invoke-Api PUT "/api/events/$ev/attendance" $mark $org
Check "Organiser marks two bookings (200)" ($r.Status -eq 200) "got $($r.Status): $($r.Detail)"
Check "Response says 2 updated" ($r.Data.updated -eq 2) "updated $($r.Data.updated)"

$r = Invoke-Api GET "/api/events/$ev/participants?status=Confirmed" $null $org
$r1 = @(@($r.Data.items) | Where-Object { $_.bookingId -eq $b1 })
$r2 = @(@($r.Data.items) | Where-Object { $_.bookingId -eq $b2 })
$r3 = @(@($r.Data.items) | Where-Object { $_.bookingId -eq $b3 })
Check "Booking 1 shows Present" (($r1.Count -eq 1) -and ($r1[0].attendanceStatus -eq "Present")) "got $($r1[0].attendanceStatus)"
Check "Booking 2 shows Absent" (($r2.Count -eq 1) -and ($r2[0].attendanceStatus -eq "Absent")) "got $($r2[0].attendanceStatus)"
Check "Booking 3 is still not marked" (($r3.Count -eq 1) -and ($null -eq $r3[0].attendanceStatus)) "got $($r3[0].attendanceStatus)"

$change = @{ items = @( @{ bookingId = $b2; status = "Present" } ) }
$r = Invoke-Api PUT "/api/events/$ev/attendance" $change $org
Check "A mark can be changed later (200)" ($r.Status -eq 200) "got $($r.Status): $($r.Detail)"
$r = Invoke-Api GET "/api/events/$ev/participants?status=Confirmed" $null $org
$r2 = @(@($r.Data.items) | Where-Object { $_.bookingId -eq $b2 })
Check "Booking 2 now shows Present" ($r2[0].attendanceStatus -eq "Present") "got $($r2[0].attendanceStatus)"

$r = Invoke-Api PUT "/api/events/$ev/attendance" @{ items = @( @{ bookingId = $b4; status = "Present" } ) } $org
Check "Cannot mark a cancelled booking (400)" ($r.Status -eq 400) "got $($r.Status)"

$r = Invoke-Api PUT "/api/events/$ev/attendance" @{ items = @( @{ bookingId = 999999999; status = "Present" } ) } $org
Check "Unknown booking id is rejected (400)" ($r.Status -eq 400) "got $($r.Status)"

$r = Invoke-Api PUT "/api/events/$ev/attendance" @{ items = @( @{ bookingId = $b1; status = "Maybe" } ) } $org
Check "Invalid status value is rejected (400)" ($r.Status -eq 400) "got $($r.Status)"

$r = Invoke-Api PUT "/api/events/$ev/attendance" @{ items = @() } $org
Check "Empty list is rejected (400)" ($r.Status -eq 400) "got $($r.Status)"

$draft = New-TestEvent "Organiser Tools Draft" 5 $false
$r = Invoke-Api PUT "/api/events/$draft/attendance" @{ items = @( @{ bookingId = $b1; status = "Present" } ) } $org
Check "Attendance on a draft event is rejected (409)" ($r.Status -eq 409) "got $($r.Status)"

# ---- event report ----
Write-Host "`n--- Event report ---"
$r = Invoke-Api GET "/api/events/$ev/report" $null $part
Check "Participant cannot view the report (403)" ($r.Status -eq 403) "got $($r.Status)"

$r = Invoke-Api GET "/api/events/$ev/report" $null $org
Check "Organiser can view the report (200)" ($r.Status -eq 200) "got $($r.Status)"
$rep = $r.Data
Check "Report: 3 confirmed, 1 cancelled" (($rep.confirmedBookings -eq 3) -and ($rep.cancelledBookings -eq 1)) "confirmed $($rep.confirmedBookings), cancelled $($rep.cancelledBookings)"
Check "Report: 2 present, 0 absent, 1 not marked" (($rep.attendancePresent -eq 2) -and ($rep.attendanceAbsent -eq 0) -and ($rep.attendanceNotMarked -eq 1)) "present $($rep.attendancePresent), absent $($rep.attendanceAbsent), unmarked $($rep.attendanceNotMarked)"
Check "Report: fill rate 60 percent (3 of 5 seats)" ([math]::Abs([double]$rep.fillRatePercent - 60) -lt 0.1) "got $($rep.fillRatePercent)"
Check "Report: cancellation rate 25 percent (1 of 4 bookings)" ([math]::Abs([double]$rep.cancellationRatePercent - 25) -lt 0.1) "got $($rep.cancellationRatePercent)"
Check "Report: attendance rate 66.7 percent (2 of 3)" ([math]::Abs([double]$rep.attendanceRatePercent - 66.7) -lt 0.1) "got $($rep.attendanceRatePercent)"

# ---- CSV export ----
Write-Host "`n--- CSV export ---"
$r = Invoke-Api GET "/api/events/$ev/participants/export" $null $part
Check "Participant cannot export (403)" ($r.Status -eq 403) "got $($r.Status)"

$r = Invoke-Api GET "/api/events/$ev/participants/export" $null $org
Check "Organiser can export a CSV (200)" ($r.Status -eq 200) "got $($r.Status): $($r.Detail)"
$csv = [string]$r.Data
Check "CSV has the header row" ($csv -like "*Booking ID*Attendance*")
Check "CSV contains the test users' emails" (($csv -like "*$($p1.Email)*") -and ($csv -like "*$($p4.Email)*"))
Check "CSV shows attendance values" (($csv -like "*Present*") -and ($csv -like "*Not marked*"))
Check "Formula-like name is neutralised with an apostrophe" (($csv -like "*'=1+1*") -and ($csv -notlike "*,=1+1,*"))

# ---- dashboards ----
Write-Host "`n--- Dashboards ---"
$r = Invoke-Api GET "/api/dashboard/organiser"
Check "Anonymous cannot open the organiser dashboard (401)" ($r.Status -eq 401) "got $($r.Status)"

$r = Invoke-Api GET "/api/dashboard/organiser" $null $part
Check "Participant cannot open the organiser dashboard (403)" ($r.Status -eq 403) "got $($r.Status)"

$r = Invoke-Api GET "/api/dashboard/organiser" $null $org
Check "Organiser dashboard loads (200)" ($r.Status -eq 200) "got $($r.Status): $($r.Detail)"
$d = $r.Data
Check "Dashboard counts at least 3 confirmed bookings" ($d.confirmedBookings -ge 3) "got $($d.confirmedBookings)"
Check "Dashboard counts at least 1 cancelled booking" ($d.cancelledBookings -ge 1) "got $($d.cancelledBookings)"
Check "Dashboard lists all 4 event statuses" (@($d.eventsByStatus).Count -eq 4) "got $(@($d.eventsByStatus).Count)"
Check "Dashboard has exactly 14 days of registrations" (@($d.registrationsLast14Days).Count -eq 14) "got $(@($d.registrationsLast14Days).Count)"
$today = @($d.registrationsLast14Days)[13]
Check "Today's registrations are counted (at least 4)" ($today.count -ge 4) "got $($today.count)"
Check "Top events list is not empty" (@($d.topEvents).Count -ge 1)
Check "Bookings by category is not empty" (@($d.bookingsByCategory).Count -ge 1)

$r = Invoke-Api GET "/api/dashboard/admin" $null $org
Check "Organiser cannot open the admin dashboard (403)" ($r.Status -eq 403) "got $($r.Status)"

$r = Invoke-Api GET "/api/dashboard/admin" $null $admin
Check "Admin dashboard loads (200)" ($r.Status -eq 200) "got $($r.Status): $($r.Detail)"
$a = $r.Data
Check "Admin dashboard counts users (at least 7)" ($a.users.totalUsers -ge 7) "got $($a.users.totalUsers)"
Check "Admin dashboard lists the 3 roles" (@($a.users.usersByRole).Count -eq 3) "got $(@($a.users.usersByRole).Count)"
Check "Platform bookings are at least the organiser's" ($a.platform.confirmedBookings -ge $d.confirmedBookings) "platform $($a.platform.confirmedBookings) vs organiser $($d.confirmedBookings)"

# ---- clean up ----
foreach ($id in $createdEvents) {
    $e = (Invoke-Api GET "/api/events/$id" $null $org).Data
    if ($e.status -eq "Published") { Invoke-Api POST "/api/events/$id/cancel" $null $org | Out-Null }
    elseif ($e.status -eq "Draft") { Invoke-Api DELETE "/api/events/$id" $null $org | Out-Null }
}
$r = Invoke-Api GET "/api/events?search=$stamp"
Check "Clean-up: none of this run's events are still public" ($r.Data.total -eq 0) "total $($r.Data.total)"

Write-Host ""
if ($script:failures -eq 0) { Write-Host "ALL CHECKS PASSED" -ForegroundColor Green }
else { Write-Host "$($script:failures) CHECK(S) FAILED" -ForegroundColor Red }
