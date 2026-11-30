# Quick end-to-end check of registration, login, JWT and role protection.
# Start the API first:  dotnet run --project src/EventManagement.Api --urls http://localhost:5080
# Run from the backend folder:  powershell -ExecutionPolicy Bypass -File .\scripts\smoke-test-auth.ps1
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
            # Some endpoints (like /health) return plain text, not JSON.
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

$stamp = Get-Date -Format "yyyyMMddHHmmss"
$newEmail = "student$stamp@example.com"
$newPassword = "Test$stamp" + "xY9"

# 1. Registration
$r = Invoke-Api POST "/api/auth/register" @{ fullName = "Test Student"; email = $newEmail; password = $newPassword }
Check "Register new participant returns 201" ($r.Status -eq 201) "got $($r.Status)"
Check "New user gets the Participant role only" (($r.Data.user.roles -join ",") -eq "Participant") ($r.Data.user.roles -join ",")
$participantToken = $r.Data.token

$r = Invoke-Api POST "/api/auth/register" @{ fullName = "Test Student"; email = $newEmail; password = $newPassword }
Check "Duplicate email returns 409" ($r.Status -eq 409) "got $($r.Status)"

$r = Invoke-Api POST "/api/auth/register" @{ fullName = "Weak Pass"; email = "weak$stamp@example.com"; password = "abc" }
Check "Weak password returns 400" ($r.Status -eq 400) "got $($r.Status)"

$r = Invoke-Api POST "/api/auth/register" @{ fullName = "Bad Email"; email = "not-an-email"; password = $newPassword }
Check "Invalid email returns 400" ($r.Status -eq 400) "got $($r.Status)"

# 2. Login
$r = Invoke-Api POST "/api/auth/login" @{ email = $newEmail; password = $newPassword }
Check "Login with correct password returns 200" ($r.Status -eq 200) "got $($r.Status)"

$r = Invoke-Api POST "/api/auth/login" @{ email = $newEmail; password = "WrongPass123" }
Check "Login with wrong password returns 401" ($r.Status -eq 401) "got $($r.Status)"

# 3. Protected endpoints
$r = Invoke-Api GET "/api/auth/me"
Check "/me without a token returns 401" ($r.Status -eq 401) "got $($r.Status)"

$r = Invoke-Api GET "/api/auth/me" $null $participantToken
Check "/me with a token returns 200" ($r.Status -eq 200) "got $($r.Status)"

$r = Invoke-Api GET "/api/auth/me" $null "not.a.real.token"
Check "/me with a garbage token returns 401" ($r.Status -eq 401) "got $($r.Status)"

# 4. Role protection
$r = Invoke-Api GET "/api/admin/ping" $null $participantToken
Check "Participant is blocked from admin endpoint (403)" ($r.Status -eq 403) "got $($r.Status)"

$r = Invoke-Api POST "/api/auth/login" @{ email = $AdminEmail; password = $adminPassword }
Check "Seeded admin can log in" ($r.Status -eq 200) "got $($r.Status)"
$adminToken = $r.Data.token
Check "Admin has the SuperAdmin role" (($r.Data.user.roles -contains "SuperAdmin")) ($r.Data.user.roles -join ",")

$r = Invoke-Api GET "/api/admin/ping" $null $adminToken
Check "Admin can use admin endpoint (200)" ($r.Status -eq 200) "got $($r.Status)"

$r = Invoke-Api POST "/api/auth/login" @{ email = $OrganiserEmail; password = $demoPassword }
Check "Seeded organiser can log in" ($r.Status -eq 200) "got $($r.Status)"
Check "Organiser has the Organiser role" (($r.Data.user.roles -contains "Organiser")) ($r.Data.user.roles -join ",")

$r = Invoke-Api POST "/api/auth/login" @{ email = $ParticipantEmail; password = $demoPassword }
Check "Seeded demo participant can log in" ($r.Status -eq 200) "got $($r.Status)"
Check "Demo participant has the Participant role" (($r.Data.user.roles -contains "Participant")) ($r.Data.user.roles -join ",")

$r = Invoke-Api GET "/health"
Check "/health returns 200" ($r.Status -eq 200) "got $($r.Status)"

Write-Host ""
if ($script:failures -eq 0) { Write-Host "ALL CHECKS PASSED" -ForegroundColor Green }
else { Write-Host "$($script:failures) CHECK(S) FAILED" -ForegroundColor Red }
