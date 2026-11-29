# End-to-end check of categories and events (create, publish, search, permissions, cancel, delete).
# Start the API first:  dotnet run --project src/EventManagement.Api --urls http://localhost:5080
# Run from the backend folder:  powershell -ExecutionPolicy Bypass -File .\scripts\smoke-test-events.ps1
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
        return [pscustomobject]@{ Status = [int]$resp.StatusCode; Data = $data }
    }
    catch {
        $status = 0
        if ($_.Exception.Response) { $status = [int]$_.Exception.Response.StatusCode }
        return [pscustomobject]@{ Status = $status; Data = $null }
    }
}

$script:failures = 0
function Check([string]$name, [bool]$ok, $detail = "") {
    if ($ok) { Write-Host "PASS  $name" -ForegroundColor Green }
    else { Write-Host "FAIL  $name  $detail" -ForegroundColor Red; $script:failures++ }
}

function Utc([int]$days) { return (Get-Date).ToUniversalTime().AddDays($days).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'") }

# ---- log in as each role ----
$admin = (Invoke-Api POST "/api/auth/login" @{ email = $AdminEmail; password = $adminPassword }).Data.token
$org = (Invoke-Api POST "/api/auth/login" @{ email = $OrganiserEmail; password = $demoPassword }).Data.token
$part = (Invoke-Api POST "/api/auth/login" @{ email = $ParticipantEmail; password = $demoPassword }).Data.token
Check "Logged in as admin, organiser and participant" ($admin -and $org -and $part)
if (-not ($admin -and $org -and $part)) { Write-Host "Cannot continue without all three logins." -ForegroundColor Red; exit 1 }

$stamp = Get-Date -Format "HHmmss"

# ---- categories ----
$r = Invoke-Api GET "/api/categories"
Check "Anyone can list categories (200)" ($r.Status -eq 200) "got $($r.Status)"
Check "At least 6 seeded categories" (@($r.Data).Count -ge 6) "count $(@($r.Data).Count)"
$categoryId = @($r.Data)[0].id
$technologyId = (@($r.Data) | Where-Object { $_.name -eq "Technology" }).id

$r = Invoke-Api POST "/api/categories" @{ name = "Test Category $stamp" } $part
Check "Participant cannot create a category (403)" ($r.Status -eq 403) "got $($r.Status)"

$r = Invoke-Api POST "/api/categories" @{ name = "Test Category $stamp"; description = "temporary" } $org
Check "Organiser can create a category (201)" ($r.Status -eq 201) "got $($r.Status)"
$tempCategoryId = $r.Data.id

$r = Invoke-Api POST "/api/categories" @{ name = "Test Category $stamp" } $org
Check "Duplicate category name returns 409" ($r.Status -eq 409) "got $($r.Status)"

$r = Invoke-Api DELETE "/api/categories/$tempCategoryId" $null $org
Check "Empty category can be deleted (204)" ($r.Status -eq 204) "got $($r.Status)"

$r = Invoke-Api DELETE "/api/categories/$technologyId" $null $org
Check "Category that has events cannot be deleted (409)" ($r.Status -eq 409) "got $($r.Status)"

# ---- public listing and search ----
$r = Invoke-Api GET "/api/events"
Check "Anyone can list events (200)" ($r.Status -eq 200) "got $($r.Status)"
Check "At least 5 published demo events are listed" ($r.Data.total -ge 5) "total $($r.Data.total)"
$drafts = @(@($r.Data.items) | Where-Object { $_.title -like "*Cultural Fest*" })
Check "Draft events are not in the public list" ($drafts.Count -eq 0) "found $($drafts.Count)"

$r = Invoke-Api GET "/api/events?search=yoga"
$yoga = @(@($r.Data.items) | Where-Object { $_.title -like "*Yoga*" })
Check "Search for 'yoga' finds the yoga session" ($yoga.Count -ge 1) "status $($r.Status), total $($r.Data.total), titles: $((@($r.Data.items) | ForEach-Object { $_.title }) -join ' | ')"

$r = Invoke-Api GET "/api/events?categoryId=$technologyId"
$wrong = @($r.Data.items) | Where-Object { $_.categoryId -ne $technologyId }
Check "Category filter only returns that category" (($r.Status -eq 200) -and ($r.Data.total -ge 1) -and (@($wrong).Count -eq 0))

$r = Invoke-Api GET "/api/events?status=NotAStatus" $null $org
$r2 = Invoke-Api GET "/api/events/manage?status=NotAStatus" $null $org
Check "Invalid status filter returns 400" ($r2.Status -eq 400) "got $($r2.Status)"

# ---- create event: permissions and validation ----
$good = @{
    title = "Smoke Test Event $stamp"; description = "Created by the smoke test"; location = "Room 101"
    categoryId = $categoryId; startTimeUtc = (Utc 20); endTimeUtc = (Utc 21)
    capacity = 10; waitlistEnabled = $true
}

$r = Invoke-Api POST "/api/events" $good
Check "Anonymous cannot create an event (401)" ($r.Status -eq 401) "got $($r.Status)"

$r = Invoke-Api POST "/api/events" $good $part
Check "Participant cannot create an event (403)" ($r.Status -eq 403) "got $($r.Status)"

$bad = $good.Clone(); $bad.capacity = 0
$r = Invoke-Api POST "/api/events" $bad $org
Check "Capacity 0 is rejected (400)" ($r.Status -eq 400) "got $($r.Status)"

$bad = $good.Clone(); $bad.endTimeUtc = (Utc 19)
$r = Invoke-Api POST "/api/events" $bad $org
Check "End before start is rejected (400)" ($r.Status -eq 400) "got $($r.Status)"

$bad = $good.Clone(); $bad.startTimeUtc = (Utc -2); $bad.endTimeUtc = (Utc -1)
$r = Invoke-Api POST "/api/events" $bad $org
Check "Start in the past is rejected (400)" ($r.Status -eq 400) "got $($r.Status)"

$bad = $good.Clone(); $bad.categoryId = 999999
$r = Invoke-Api POST "/api/events" $bad $org
Check "Unknown category is rejected (400)" ($r.Status -eq 400) "got $($r.Status)"

# ---- create, view, publish ----
$r = Invoke-Api POST "/api/events" $good $org
Check "Organiser can create an event (201)" ($r.Status -eq 201) "got $($r.Status)"
Check "New event starts as Draft" ($r.Data.status -eq "Draft") "status $($r.Data.status)"
$eventId = $r.Data.id

$r = Invoke-Api GET "/api/events/$eventId"
Check "Anonymous cannot see a draft (404)" ($r.Status -eq 404) "got $($r.Status)"

$r = Invoke-Api GET "/api/events/$eventId" $null $org
Check "Owner can see their draft (200)" ($r.Status -eq 200) "got $($r.Status)"
Check "Owner gets canManage = true" ($r.Data.canManage -eq $true)

$r = Invoke-Api GET "/api/events/$eventId" $null $part
Check "Participant cannot see someone's draft (404)" ($r.Status -eq 404) "got $($r.Status)"

$r = Invoke-Api POST "/api/events/$eventId/publish" $null $part
Check "Participant cannot publish (403)" ($r.Status -eq 403) "got $($r.Status)"

$r = Invoke-Api POST "/api/events/$eventId/publish" $null $org
Check "Organiser can publish (200)" ($r.Status -eq 200) "got $($r.Status)"
Check "Event is now Published" ($r.Data.status -eq "Published") "status $($r.Data.status)"

$r = Invoke-Api GET "/api/events/$eventId"
Check "Anonymous can now see the published event (200)" ($r.Status -eq 200) "got $($r.Status)"
Check "Published event has 10 seats left and registration open" (($r.Data.seatsLeft -eq 10) -and ($r.Data.isRegistrationOpen -eq $true))

$r = Invoke-Api GET "/api/events?search=Smoke Test Event $stamp"
Check "Search finds the new event" ($r.Data.total -eq 1) "total $($r.Data.total)"

# ---- update ----
$upd = $good.Clone(); $upd.capacity = 20; $upd.title = "Smoke Test Event $stamp (updated)"
$r = Invoke-Api PUT "/api/events/$eventId" $upd $org
Check "Owner can update the event (200)" ($r.Status -eq 200) "got $($r.Status)"
Check "Capacity was updated to 20" ($r.Data.capacity -eq 20) "capacity $($r.Data.capacity)"

$r = Invoke-Api PUT "/api/events/$eventId" $upd $part
Check "Participant cannot update (403)" ($r.Status -eq 403) "got $($r.Status)"

$upd.location = "Room 202 (moved by admin)"
$r = Invoke-Api PUT "/api/events/$eventId" $upd $admin
Check "Super Admin can update any event (200)" ($r.Status -eq 200) "got $($r.Status)"

# ---- manage list ----
$r = Invoke-Api GET "/api/events/manage?pageSize=50" $null $org
Check "Organiser manage list works (200)" ($r.Status -eq 200) "got $($r.Status)"
$mine = @(@($r.Data.items) | Where-Object { $_.id -eq $eventId })
Check "Manage list includes the new event" ($mine.Count -eq 1) "eventId $eventId, total $($r.Data.total), ids on this page: $((@($r.Data.items) | ForEach-Object { $_.id }) -join ',')"

$r = Invoke-Api GET "/api/events/manage" $null $part
Check "Participant cannot use manage list (403)" ($r.Status -eq 403) "got $($r.Status)"

# ---- delete rules, unpublish, cancel ----
$r = Invoke-Api DELETE "/api/events/$eventId" $null $org
Check "Published event cannot be deleted (409)" ($r.Status -eq 409) "got $($r.Status)"

$r = Invoke-Api POST "/api/events/$eventId/unpublish" $null $org
Check "Organiser can unpublish (200)" ($r.Status -eq 200) "got $($r.Status)"
Check "Event is Draft again" ($r.Data.status -eq "Draft") "status $($r.Data.status)"

$r = Invoke-Api DELETE "/api/events/$eventId" $null $org
Check "Draft event can be deleted (204)" ($r.Status -eq 204) "got $($r.Status)"

$r = Invoke-Api GET "/api/events/$eventId" $null $org
Check "Deleted event is gone (404)" ($r.Status -eq 404) "got $($r.Status)"

$r = Invoke-Api POST "/api/events" $good $org
$cancelId = $r.Data.id
Invoke-Api POST "/api/events/$cancelId/publish" $null $org | Out-Null
$r = Invoke-Api POST "/api/events/$cancelId/cancel" $null $org
Check "Organiser can cancel an event (200)" ($r.Status -eq 200) "got $($r.Status)"
Check "Event is now Cancelled" ($r.Data.status -eq "Cancelled") "status $($r.Data.status)"

$r = Invoke-Api GET "/api/events?search=Smoke Test Event $stamp"
Check "Cancelled event disappears from the public list" ($r.Data.total -eq 0) "total $($r.Data.total)"

$r = Invoke-Api POST "/api/events/$cancelId/publish" $null $org
Check "A cancelled event cannot be published again (400)" ($r.Status -eq 400) "got $($r.Status)"

Write-Host ""
if ($script:failures -eq 0) { Write-Host "ALL CHECKS PASSED" -ForegroundColor Green }
else { Write-Host "$($script:failures) CHECK(S) FAILED" -ForegroundColor Red }
