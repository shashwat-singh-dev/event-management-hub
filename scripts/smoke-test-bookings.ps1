# End-to-end check of bookings, waitlist, notifications, event cancellation and the overbooking protection.
# Start the API first:  dotnet run --project src/EventManagement.Api --urls http://localhost:5080
# Run from the backend folder:  powershell -ExecutionPolicy Bypass -File .\scripts\smoke-test-bookings.ps1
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
    if ($null -ne $Body) { $params["Body"] = ($Body | ConvertTo-Json) }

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

$org = Get-LoginToken "organiser" $OrganiserEmail $demoPassword
$part = Get-LoginToken "participant" $ParticipantEmail $demoPassword
if (-not ($org -and $part)) { Write-Host "Cannot continue without both logins." -ForegroundColor Red; exit 1 }

$stamp = Get-Date -Format "MMddHHmmss"
$testPassword = "Test${stamp}xY9"

function New-TestUser([string]$name) {
    $email = "$name$stamp@example.com"
    $r = Invoke-Api POST "/api/auth/register" @{ fullName = "Test $name"; email = $email; password = $testPassword }
    return [pscustomobject]@{ Email = $email; Token = $r.Data.token }
}

$categoryId = @((Invoke-Api GET "/api/categories").Data)[0].id
$createdEvents = @()

function New-TestEvent([string]$title, [int]$capacity, [bool]$waitlist, [bool]$publish) {
    $body = @{
        title = "$title $stamp"; description = "Booking smoke test"; location = "Room B"
        categoryId = $categoryId; startTimeUtc = (Utc 10); endTimeUtc = (Utc 11)
        capacity = $capacity; waitlistEnabled = $waitlist
    }
    $r = Invoke-Api POST "/api/events" $body $org
    $id = $r.Data.id
    if ($publish) { Invoke-Api POST "/api/events/$id/publish" $null $org | Out-Null }
    $script:createdEvents += $id
    return $id
}

function Get-EventInfo([int]$id) { return (Invoke-Api GET "/api/events/$id").Data }

# =====================================================================
Write-Host "`n--- Scenario A: normal booking, full event, waitlist, cancellation, promotion ---"
$u1 = New-TestUser "a1"; $u2 = New-TestUser "a2"; $u3 = New-TestUser "a3"; $u4 = New-TestUser "a4"
Check "Created four test users" ($u1.Token -and $u2.Token -and $u3.Token -and $u4.Token)

$eventA = New-TestEvent "Booking Test A (3 seats, waitlist)" 3 $true $true

$r = Invoke-Api POST "/api/events/$eventA/book"
Check "Anonymous cannot book (401)" ($r.Status -eq 401) "got $($r.Status)"

$r = Invoke-Api POST "/api/events/$eventA/book" $null $part
Check "Participant can book (201)" ($r.Status -eq 201) "got $($r.Status): $($r.Detail)"
Check "Booking status is Confirmed" ($r.Data.status -eq "Confirmed") "status $($r.Data.status)"
$bookingA = $r.Data.id

Check "Seats left dropped from 3 to 2" ((Get-EventInfo $eventA).seatsLeft -eq 2) "seatsLeft $((Get-EventInfo $eventA).seatsLeft)"

$r = Invoke-Api POST "/api/events/$eventA/book" $null $part
Check "Duplicate booking is rejected (409)" ($r.Status -eq 409) "got $($r.Status)"
Check "Duplicate did not use up a seat" ((Get-EventInfo $eventA).seatsLeft -eq 2)

$r = Invoke-Api POST "/api/events/$eventA/book" $null $u1.Token
Check "Second user books (201)" ($r.Status -eq 201) "got $($r.Status): $($r.Detail)"
$r = Invoke-Api POST "/api/events/$eventA/book" $null $u2.Token
Check "Third user books the last seat (201)" ($r.Status -eq 201) "got $($r.Status): $($r.Detail)"

$info = Get-EventInfo $eventA
Check "Event is now full (0 seats left, 3 confirmed)" (($info.seatsLeft -eq 0) -and ($info.confirmedCount -eq 3) -and ($info.isFull -eq $true))

$r = Invoke-Api POST "/api/events/$eventA/book" $null $u3.Token
Check "Booking a full event is rejected (409)" ($r.Status -eq 409) "got $($r.Status)"
Check "Error message points to the waitlist" ($r.Detail -like "*waitlist*") "message: $($r.Detail)"

$r = Invoke-Api POST "/api/events/$eventA/waitlist" $null $u3.Token
Check "Full event: user joins the waitlist (201)" ($r.Status -eq 201) "got $($r.Status): $($r.Detail)"
Check "First on the waitlist has position 1" ($r.Data.position -eq 1) "position $($r.Data.position)"
$r = Invoke-Api POST "/api/events/$eventA/waitlist" $null $u4.Token
Check "Second user joins the waitlist at position 2" (($r.Status -eq 201) -and ($r.Data.position -eq 2)) "got $($r.Status), position $($r.Data.position)"

$r = Invoke-Api POST "/api/events/$eventA/waitlist" $null $u3.Token
Check "Joining the waitlist twice is rejected (409)" ($r.Status -eq 409) "got $($r.Status)"

$r = Invoke-Api GET "/api/events/$eventA/my-status" $null $u3.Token
Check "my-status shows waitlisted at position 1" (($r.Data.isOnWaitlist -eq $true) -and ($r.Data.waitlistPosition -eq 1) -and ($r.Data.isBooked -eq $false))

$r = Invoke-Api DELETE "/api/bookings/$bookingA" $null $u1.Token
Check "Cannot cancel someone else's booking (404)" ($r.Status -eq 404) "got $($r.Status)"

$r = Invoke-Api DELETE "/api/bookings/$bookingA" $null $part
Check "Owner cancels the booking (200)" ($r.Status -eq 200) "got $($r.Status): $($r.Detail)"
Check "Booking status is Cancelled" ($r.Data.status -eq "Cancelled") "status $($r.Data.status)"

$r = Invoke-Api DELETE "/api/bookings/$bookingA" $null $part
Check "Cancelling twice is rejected (409)" ($r.Status -eq 409) "got $($r.Status)"

$r = Invoke-Api GET "/api/events/$eventA/my-status" $null $u3.Token
Check "Waitlisted user was promoted to a booking automatically" (($r.Data.isBooked -eq $true) -and ($r.Data.isOnWaitlist -eq $false)) "isBooked $($r.Data.isBooked), onWaitlist $($r.Data.isOnWaitlist)"

$info = Get-EventInfo $eventA
Check "Event is still full after the hand-off (3 confirmed)" (($info.confirmedCount -eq 3) -and ($info.seatsLeft -eq 0)) "confirmed $($info.confirmedCount)"

$r = Invoke-Api GET "/api/events/$eventA/my-status" $null $u4.Token
Check "Next waitlisted user moved up to position 1" ($r.Data.waitlistPosition -eq 1) "position $($r.Data.waitlistPosition)"

$r = Invoke-Api GET "/api/notifications" $null $u3.Token
$promoted = @(@($r.Data.items) | Where-Object { $_.type -eq "WaitlistPromoted" })
Check "Promoted user received a WaitlistPromoted notification" ($promoted.Count -ge 1) "types: $((@($r.Data.items) | ForEach-Object { $_.type }) -join ',')"

$r = Invoke-Api GET "/api/notifications/unread-count" $null $u3.Token
$unreadBefore = [int]$r.Data.count
Check "Unread count is at least 2 (waitlist joined + promoted)" ($unreadBefore -ge 2) "count $unreadBefore"

$r = Invoke-Api POST "/api/notifications/$($promoted[0].id)/read" $null $u3.Token
Check "Mark one notification as read (204)" ($r.Status -eq 204) "got $($r.Status)"
$r = Invoke-Api GET "/api/notifications/unread-count" $null $u3.Token
Check "Unread count dropped by one" ([int]$r.Data.count -eq ($unreadBefore - 1)) "count $($r.Data.count)"

$r = Invoke-Api POST "/api/notifications/$($promoted[0].id)/read" $null $u4.Token
Check "Cannot mark someone else's notification (404)" ($r.Status -eq 404) "got $($r.Status)"

$r = Invoke-Api POST "/api/notifications/read-all" $null $u3.Token
Check "Mark all as read (204)" ($r.Status -eq 204) "got $($r.Status)"
$r = Invoke-Api GET "/api/notifications/unread-count" $null $u3.Token
Check "Unread count is 0" ([int]$r.Data.count -eq 0) "count $($r.Data.count)"

$r = Invoke-Api GET "/api/notifications"
Check "Notifications need a login (401)" ($r.Status -eq 401) "got $($r.Status)"

$r = Invoke-Api GET "/api/bookings/mine" $null $part
$cancelled = @(@($r.Data.items) | Where-Object { $_.id -eq $bookingA -and $_.status -eq "Cancelled" })
Check "Booking history keeps the cancelled booking" ($cancelled.Count -eq 1) "total $($r.Data.total)"

$r = Invoke-Api GET "/api/bookings/mine?upcomingOnly=true" $null $part
$stillThere = @(@($r.Data.items) | Where-Object { $_.id -eq $bookingA })
Check "Upcoming list does not include the cancelled booking" ($stillThere.Count -eq 0)

$r = Invoke-Api GET "/api/bookings/mine?upcomingOnly=true" $null $u1.Token
$active = @(@($r.Data.items) | Where-Object { $_.eventId -eq $eventA })
Check "Upcoming list shows the user's active booking" ($active.Count -eq 1) "total $($r.Data.total), event ids: $((@($r.Data.items) | ForEach-Object { $_.eventId }) -join ', ')"

# =====================================================================
Write-Host "`n--- Scenario B: waitlist rules and hidden drafts ---"
$eventB = New-TestEvent "Booking Test B (5 seats, waitlist on)" 5 $true $true
$r = Invoke-Api POST "/api/events/$eventB/waitlist" $null $u1.Token
Check "Cannot join the waitlist while seats are available (409)" ($r.Status -eq 409) "got $($r.Status)"

$eventB2 = New-TestEvent "Booking Test B2 (5 seats, no waitlist)" 5 $false $true
$r = Invoke-Api POST "/api/events/$eventB2/waitlist" $null $u1.Token
Check "Event without a waitlist rejects joining (409)" ($r.Status -eq 409) "got $($r.Status)"

$draft = New-TestEvent "Booking Test Draft" 5 $false $false
$r = Invoke-Api POST "/api/events/$draft/book" $null $u1.Token
Check "Booking a draft event returns 404" ($r.Status -eq 404) "got $($r.Status)"

$r = Invoke-Api POST "/api/events/999999/book" $null $u1.Token
Check "Booking an unknown event returns 404" ($r.Status -eq 404) "got $($r.Status)"

$r = Invoke-Api DELETE "/api/events/$eventB/waitlist" $null $u1.Token
Check "Leaving a waitlist you are not on returns 404" ($r.Status -eq 404) "got $($r.Status)"

# =====================================================================
Write-Host "`n--- Scenario C: 10 people grab 3 seats at the same moment ---"
function Invoke-ParallelBook([int]$eventId, [string[]]$tokens) {
    $startTicks = [DateTime]::UtcNow.AddSeconds(10).Ticks
    $jobs = foreach ($t in $tokens) {
        Start-Job -ArgumentList $BaseUrl, $eventId, $t, $startTicks -ScriptBlock {
            param($base, $id, $token, $ticks)
            $startAt = [DateTime]::new([long]$ticks, [DateTimeKind]::Utc)
            while ([DateTime]::UtcNow -lt $startAt) { Start-Sleep -Milliseconds 2 }
            try {
                $resp = Invoke-WebRequest -Uri "$base/api/events/$id/book" -Method Post -Headers @{ Authorization = "Bearer $token" } -ContentType "application/json" -UseBasicParsing
                [int]$resp.StatusCode
            }
            catch {
                if ($_.Exception.Response) { [int]$_.Exception.Response.StatusCode } else { 0 }
            }
        }
    }
    $codes = @($jobs | Wait-Job | Receive-Job)
    $jobs | Remove-Job -Force
    return $codes
}

$racers = @(); for ($i = 1; $i -le 10; $i++) { $racers += (New-TestUser "race$i") }
Check "Created 10 racing users" (@($racers | Where-Object { $_.Token }).Count -eq 10)

$eventC = New-TestEvent "Booking Test C (3 seats, race)" 3 $false $true
Write-Host "Starting 10 simultaneous booking requests (takes about 15 seconds)..."
$codes = Invoke-ParallelBook $eventC @($racers | ForEach-Object { $_.Token })
$ok = @($codes | Where-Object { $_ -eq 201 }).Count
$full = @($codes | Where-Object { $_ -eq 409 }).Count
Check "Exactly 3 of 10 succeeded (201)" ($ok -eq 3) "201s: $ok, 409s: $full, all codes: $($codes -join ',')"
Check "The other 7 were refused (409), none crashed" ($full -eq 7) "201s: $ok, 409s: $full, all codes: $($codes -join ',')"
$info = Get-EventInfo $eventC
Check "Event shows exactly 3 confirmed and 0 seats left" (($info.confirmedCount -eq 3) -and ($info.seatsLeft -eq 0)) "confirmed $($info.confirmedCount)"

# =====================================================================
Write-Host "`n--- Scenario D: one person double-clicks Book (5 requests at once) ---"
$eventD = New-TestEvent "Booking Test D (10 seats, double click)" 10 $false $true
$one = New-TestUser "double"
$codes = Invoke-ParallelBook $eventD @($one.Token, $one.Token, $one.Token, $one.Token, $one.Token)
$ok = @($codes | Where-Object { $_ -eq 201 }).Count
$dup = @($codes | Where-Object { $_ -eq 409 }).Count
Check "Only one of 5 identical requests succeeded" ($ok -eq 1) "201s: $ok, 409s: $dup, all codes: $($codes -join ',')"
Check "The other 4 were refused as duplicates (409)" ($dup -eq 4) "201s: $ok, 409s: $dup, all codes: $($codes -join ',')"
$info = Get-EventInfo $eventD
Check "Only ONE seat was used (no leaked seats)" (($info.confirmedCount -eq 1) -and ($info.seatsLeft -eq 9)) "confirmed $($info.confirmedCount), left $($info.seatsLeft)"

# =====================================================================
Write-Host "`n--- Scenario E: organiser cancels an event that has bookings and a waitlist ---"
$r = Invoke-Api POST "/api/events/$eventA/cancel" $null $part
Check "Participant cannot cancel an event (403)" ($r.Status -eq 403) "got $($r.Status)"

$r = Invoke-Api POST "/api/events/$eventA/cancel" $null $org
Check "Organiser cancels event A (200)" ($r.Status -eq 200) "got $($r.Status): $($r.Detail)"
Check "Event A is Cancelled" ($r.Data.status -eq "Cancelled") "status $($r.Data.status)"

$r = Invoke-Api GET "/api/bookings/mine" $null $u1.Token
$mine = @(@($r.Data.items) | Where-Object { $_.eventId -eq $eventA })
Check "A booked user's booking was cancelled automatically" (($mine.Count -eq 1) -and ($mine[0].status -eq "Cancelled")) "status $($mine[0].status)"

$r = Invoke-Api GET "/api/waitlist/mine" $null $u4.Token
Check "Waitlisted user was removed from the waitlist" (@($r.Data).Count -eq 0) "entries: $(@($r.Data).Count)"

$r = Invoke-Api GET "/api/notifications" $null $u1.Token
$cancelNote = @(@($r.Data.items) | Where-Object { $_.type -eq "EventCancelled" })
Check "Booked user was notified that the event was cancelled" ($cancelNote.Count -ge 1)

$r = Invoke-Api GET "/api/notifications" $null $u4.Token
$cancelNote = @(@($r.Data.items) | Where-Object { $_.type -eq "EventCancelled" })
Check "Waitlisted user was notified that the event was cancelled" ($cancelNote.Count -ge 1)

$r = Invoke-Api POST "/api/events/$eventA/book" $null $u4.Token
Check "Booking a cancelled event is rejected (409)" ($r.Status -eq 409) "got $($r.Status)"

# ---- clean up the events this script created ----
foreach ($id in $createdEvents) {
    $e = Get-EventInfo $id
    if ($e.status -eq "Published") { Invoke-Api POST "/api/events/$id/cancel" $null $org | Out-Null }
    elseif ($e.status -eq "Draft") { Invoke-Api DELETE "/api/events/$id" $null $org | Out-Null }
}
$r = Invoke-Api GET "/api/events?search=$stamp"
Check "Clean-up: none of this run's events are still public" ($r.Data.total -eq 0) "total $($r.Data.total)"

Write-Host ""
if ($script:failures -eq 0) { Write-Host "ALL CHECKS PASSED" -ForegroundColor Green }
else { Write-Host "$($script:failures) CHECK(S) FAILED" -ForegroundColor Red }
