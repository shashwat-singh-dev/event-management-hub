# Checks Super Admin user management, role changes taking effect immediately, lockout/unlock,
# password reset, and the participant profile + change password.
# Start the API first:  dotnet run --project src/EventManagement.Api --urls http://localhost:5080
# Run from the backend folder:  powershell -ExecutionPolicy Bypass -File .\scripts\smoke-test-admin.ps1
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

function Login([string]$email, [string]$password) {
    return Invoke-Api POST "/api/auth/login" @{ email = $email; password = $password }
}

# ---- reachability and logins ----
$health = Invoke-Api GET "/health"
Check "API is reachable at $BaseUrl" ($health.Status -eq 200) "status $($health.Status): $($health.Detail)"
if ($health.Status -ne 200) { Write-Host "Start the API first (see the comment at the top of this script)." -ForegroundColor Red; exit 1 }

$a = Login $AdminEmail $adminPassword
$o = Login $OrganiserEmail $demoPassword
$p = Login $ParticipantEmail $demoPassword
Check "Seeded admin, organiser and participant can log in" (($a.Status -eq 200) -and ($o.Status -eq 200) -and ($p.Status -eq 200)) "admin $($a.Status), organiser $($o.Status), participant $($p.Status)"
$admin = $a.Data.token; $org = $o.Data.token; $part = $p.Data.token
if (-not ($admin -and $org -and $part)) { Write-Host "Cannot continue without all three logins." -ForegroundColor Red; exit 1 }

$adminId = (Invoke-Api GET "/api/auth/me" $null $admin).Data.id
$stamp = Get-Date -Format "MMddHHmmss"
$pw1 = "Start${stamp}aB1"
$email1 = "mgr$stamp@example.com"
$email2 = "mgr.renamed$stamp@example.com"

# ---- who may use the admin endpoints ----
Write-Host "`n--- Access control ---"
$r = Invoke-Api GET "/api/admin/users"
Check "Anonymous cannot list users (401)" ($r.Status -eq 401) "got $($r.Status)"
$r = Invoke-Api GET "/api/admin/users" $null $part
Check "Participant cannot list users (403)" ($r.Status -eq 403) "got $($r.Status)"
$r = Invoke-Api GET "/api/admin/users" $null $org
Check "Organiser cannot list users (403)" ($r.Status -eq 403) "got $($r.Status)"
$r = Invoke-Api GET "/api/admin/users" $null $admin
Check "Super Admin can list users (200)" ($r.Status -eq 200) "got $($r.Status): $($r.Detail)"
Check "List includes at least the 3 seeded users" ($r.Data.total -ge 3) "total $($r.Data.total)"

$r = Invoke-Api POST "/api/admin/users" @{ fullName = "X Y"; email = "nope$stamp@example.com"; password = $pw1; role = "Organiser" } $org
Check "Organiser cannot create users (403)" ($r.Status -eq 403) "got $($r.Status)"

# ---- list filters ----
Write-Host "`n--- Filters ---"
$r = Invoke-Api GET "/api/admin/users?role=Organiser" $null $admin
$hit = @(@($r.Data.items) | Where-Object { $_.email -eq $OrganiserEmail })
Check "Role filter finds the seeded organiser" (($r.Status -eq 200) -and ($hit.Count -eq 1)) "status $($r.Status), total $($r.Data.total)"

$r = Invoke-Api GET "/api/admin/users?role=Wizard" $null $admin
Check "Unknown role filter is rejected (400)" ($r.Status -eq 400) "got $($r.Status)"

$r = Invoke-Api GET "/api/admin/users?search=organiser@example" $null $admin
$hit = @(@($r.Data.items) | Where-Object { $_.email -eq $OrganiserEmail })
Check "Search by email finds the organiser" ($hit.Count -eq 1) "total $($r.Data.total)"

$r = Invoke-Api GET "/api/admin/users?isActive=true" $null $admin
Check "isActive filter works (200)" ($r.Status -eq 200) "got $($r.Status)"

# ---- create user ----
Write-Host "`n--- Create user ---"
$r = Invoke-Api POST "/api/admin/users" @{ fullName = "Test Manager"; email = $email1; password = $pw1; role = "Organiser" } $admin
Check "Admin creates an Organiser (201)" ($r.Status -eq 201) "got $($r.Status): $($r.Detail)"
Check "New user has exactly the Organiser role" ((@($r.Data.roles) -join ",") -eq "Organiser") "roles $((@($r.Data.roles)) -join ',')"
$userId = $r.Data.id

$r = Invoke-Api POST "/api/admin/users" @{ fullName = "Test Manager"; email = $email1; password = $pw1; role = "Organiser" } $admin
Check "Duplicate email is rejected (409)" ($r.Status -eq 409) "got $($r.Status)"

$r = Invoke-Api POST "/api/admin/users" @{ fullName = "Test Wizard"; email = "wiz$stamp@example.com"; password = $pw1; role = "Wizard" } $admin
Check "Unknown role is rejected (400)" ($r.Status -eq 400) "got $($r.Status)"

$r = Invoke-Api POST "/api/admin/users" @{ fullName = "Test Weak"; email = "weak$stamp@example.com"; password = "abc"; role = "Participant" } $admin
Check "Weak password is rejected (400)" ($r.Status -eq 400) "got $($r.Status)"

$r = Login $email1 $pw1
Check "The new Organiser can log in (200)" ($r.Status -eq 200) "got $($r.Status): $($r.Detail)"
$tok1 = $r.Data.token
$r = Invoke-Api GET "/api/events/manage" $null $tok1
Check "The new Organiser can use organiser endpoints (200)" ($r.Status -eq 200) "got $($r.Status)"

# ---- get and update ----
Write-Host "`n--- Get and update ---"
$r = Invoke-Api GET "/api/admin/users/$userId" $null $admin
Check "Admin can read one user (200)" (($r.Status -eq 200) -and ($r.Data.email -eq $email1)) "got $($r.Status)"

$r = Invoke-Api GET "/api/admin/users/does-not-exist" $null $admin
Check "Unknown user returns 404" ($r.Status -eq 404) "got $($r.Status)"

$r = Invoke-Api PUT "/api/admin/users/$userId" @{ fullName = "Renamed Manager"; email = $OrganiserEmail } $admin
Check "Changing to an email that is taken is rejected (409)" ($r.Status -eq 409) "got $($r.Status)"

$r = Invoke-Api PUT "/api/admin/users/$userId" @{ fullName = "Renamed Manager"; email = $email2 } $admin
Check "Admin updates name and email (200)" ($r.Status -eq 200) "got $($r.Status): $($r.Detail)"
Check "Name and email were changed" (($r.Data.fullName -eq "Renamed Manager") -and ($r.Data.email -eq $email2)) "name $($r.Data.fullName), email $($r.Data.email)"

$r = Login $email1 $pw1
Check "Old email no longer works for login (401)" ($r.Status -eq 401) "got $($r.Status)"
$r = Login $email2 $pw1
Check "New email works for login (200)" ($r.Status -eq 200) "got $($r.Status): $($r.Detail)"

# ---- role changes take effect immediately ----
Write-Host "`n--- Role change ---"
$r = Invoke-Api PUT "/api/admin/users/$userId/role" @{ role = "Wizard" } $admin
Check "Unknown role is rejected (400)" ($r.Status -eq 400) "got $($r.Status)"

$r = Invoke-Api PUT "/api/admin/users/$userId/role" @{ role = "Participant" } $admin
Check "Admin changes the role to Participant (200)" ($r.Status -eq 200) "got $($r.Status): $($r.Detail)"
Check "User now has only the Participant role" ((@($r.Data.roles) -join ",") -eq "Participant") "roles $((@($r.Data.roles)) -join ',')"

$r = Invoke-Api GET "/api/events/manage" $null $tok1
Check "The OLD token stops working right after the role change (401)" ($r.Status -eq 401) "got $($r.Status)"

$r = Login $email2 $pw1
$tok2 = $r.Data.token
$r = Invoke-Api GET "/api/events/manage" $null $tok2
Check "A fresh login as Participant cannot use organiser endpoints (403)" ($r.Status -eq 403) "got $($r.Status)"

# ---- admins cannot lock themselves out ----
Write-Host "`n--- Self-protection ---"
$r = Invoke-Api PUT "/api/admin/users/$adminId/role" @{ role = "Participant" } $admin
Check "Admin cannot change their own role (409)" ($r.Status -eq 409) "got $($r.Status)"
$r = Invoke-Api POST "/api/admin/users/$adminId/deactivate" $null $admin
Check "Admin cannot deactivate themselves (409)" ($r.Status -eq 409) "got $($r.Status)"
$r = Invoke-Api POST "/api/admin/users/$adminId/reset-password" $null $admin
Check "Admin cannot reset their own password here (409)" ($r.Status -eq 409) "got $($r.Status)"

# ---- deactivate / activate ----
Write-Host "`n--- Deactivate and reactivate ---"
$r = Invoke-Api GET "/api/auth/me" $null $tok2
Check "Active user's token works (200)" ($r.Status -eq 200) "got $($r.Status)"

$r = Invoke-Api POST "/api/admin/users/$userId/deactivate" $null $admin
Check "Admin deactivates the user (200)" (($r.Status -eq 200) -and ($r.Data.isActive -eq $false)) "got $($r.Status)"

$r = Invoke-Api GET "/api/auth/me" $null $tok2
Check "A deactivated user's existing token stops working at once (401)" ($r.Status -eq 401) "got $($r.Status)"

$r = Login $email2 $pw1
Check "A deactivated user cannot log in (401)" ($r.Status -eq 401) "got $($r.Status)"

$r = Invoke-Api GET "/api/admin/users?isActive=false&search=$email2" $null $admin
$hit = @(@($r.Data.items) | Where-Object { $_.id -eq $userId })
Check "Inactive filter lists the deactivated user" ($hit.Count -eq 1) "total $($r.Data.total)"

$r = Invoke-Api POST "/api/admin/users/$userId/activate" $null $admin
Check "Admin reactivates the user (200)" (($r.Status -eq 200) -and ($r.Data.isActive -eq $true)) "got $($r.Status)"
$r = Login $email2 $pw1
Check "The reactivated user can log in again (200)" ($r.Status -eq 200) "got $($r.Status)"

# ---- lockout and unlock ----
Write-Host "`n--- Lockout and unlock ---"
for ($i = 1; $i -le 5; $i++) { Login $email2 "WrongPassword$i" | Out-Null }
$r = Login $email2 $pw1
Check "After 5 wrong passwords even the right one is refused (401)" ($r.Status -eq 401) "got $($r.Status)"
Check "The message says the account is temporarily locked" ($r.Detail -like "*Too many*") "message: $($r.Detail)"

$r = Invoke-Api GET "/api/admin/users/$userId" $null $admin
Check "Admin sees the account as locked out" ($r.Data.isLockedOut -eq $true) "isLockedOut $($r.Data.isLockedOut)"

$r = Invoke-Api POST "/api/admin/users/$userId/unlock" $null $admin
Check "Admin unlocks the account (200)" (($r.Status -eq 200) -and ($r.Data.isLockedOut -eq $false)) "got $($r.Status)"
$r = Login $email2 $pw1
Check "The user can log in after the unlock (200)" ($r.Status -eq 200) "got $($r.Status): $($r.Detail)"

# ---- password reset ----
Write-Host "`n--- Password reset ---"
$r = Invoke-Api POST "/api/admin/users/$userId/reset-password" $null $org
Check "Organiser cannot reset passwords (403)" ($r.Status -eq 403) "got $($r.Status)"

$r = Invoke-Api POST "/api/admin/users/$userId/reset-password" $null $admin
Check "Admin resets the password (200)" ($r.Status -eq 200) "got $($r.Status): $($r.Detail)"
$temp = [string]$r.Data.temporaryPassword
Check "A temporary password of at least 12 characters is returned" ($temp.Length -ge 12) "length $($temp.Length)"

$r = Login $email2 $pw1
Check "The old password stops working (401)" ($r.Status -eq 401) "got $($r.Status)"
$r = Login $email2 $temp
Check "The temporary password works (200)" ($r.Status -eq 200) "got $($r.Status): $($r.Detail)"
$tok3 = $r.Data.token

# ---- roles list ----
Write-Host "`n--- Roles ---"
$r = Invoke-Api GET "/api/admin/roles" $null $org
Check "Organiser cannot view role management (403)" ($r.Status -eq 403) "got $($r.Status)"
$r = Invoke-Api GET "/api/admin/roles" $null $admin
Check "Admin lists the 3 roles with user counts (200)" (($r.Status -eq 200) -and (@($r.Data).Count -eq 3)) "got $($r.Status), count $(@($r.Data).Count)"
$participantRole = @(@($r.Data) | Where-Object { $_.name -eq "Participant" })
Check "Participant role has at least 1 user" (($participantRole.Count -eq 1) -and ($participantRole[0].userCount -ge 1))

# ---- profile ----
Write-Host "`n--- Profile and change password ---"
$r = Invoke-Api GET "/api/profile"
Check "Anonymous cannot open a profile (401)" ($r.Status -eq 401) "got $($r.Status)"

$r = Invoke-Api GET "/api/profile" $null $tok3
Check "User reads their own profile (200)" (($r.Status -eq 200) -and ($r.Data.email -eq $email2)) "got $($r.Status)"

$r = Invoke-Api PUT "/api/profile" @{ fullName = "My New Name"; phoneNumber = "+91 98765 43210" } $tok3
Check "User updates name and phone (200)" ($r.Status -eq 200) "got $($r.Status): $($r.Detail)"
Check "Profile shows the new values" (($r.Data.fullName -eq "My New Name") -and ($r.Data.phoneNumber -eq "+91 98765 43210")) "name $($r.Data.fullName), phone $($r.Data.phoneNumber)"

$r = Invoke-Api PUT "/api/profile" @{ fullName = "My New Name"; phoneNumber = "abc" } $tok3
Check "An invalid phone number is rejected (400)" ($r.Status -eq 400) "got $($r.Status)"

$r = Invoke-Api PUT "/api/profile" @{ fullName = "A" } $tok3
Check "A one-letter name is rejected (400)" ($r.Status -eq 400) "got $($r.Status)"

$pw2 = "Fresh${stamp}cD2"
$r = Invoke-Api POST "/api/profile/change-password" @{ currentPassword = "WrongCurrent9"; newPassword = $pw2 } $tok3
Check "Wrong current password is rejected (400)" ($r.Status -eq 400) "got $($r.Status)"

$r = Invoke-Api POST "/api/profile/change-password" @{ currentPassword = $temp; newPassword = $temp } $tok3
Check "Reusing the same password is rejected (400)" ($r.Status -eq 400) "got $($r.Status)"

$r = Invoke-Api POST "/api/profile/change-password" @{ currentPassword = $temp; newPassword = "short" } $tok3
Check "A weak new password is rejected (400)" ($r.Status -eq 400) "got $($r.Status)"

$r = Invoke-Api POST "/api/profile/change-password" @{ currentPassword = $temp; newPassword = $pw2 } $tok3
Check "Changing the password works (204)" ($r.Status -eq 204) "got $($r.Status): $($r.Detail)"

$r = Login $email2 $temp
Check "The previous password no longer works (401)" ($r.Status -eq 401) "got $($r.Status)"
$r = Login $email2 $pw2
Check "The new password works (200)" ($r.Status -eq 200) "got $($r.Status): $($r.Detail)"

# ---- clean up: deactivate the test account ----
Invoke-Api POST "/api/admin/users/$userId/deactivate" $null $admin | Out-Null

Write-Host ""
if ($script:failures -eq 0) { Write-Host "ALL CHECKS PASSED" -ForegroundColor Green }
else { Write-Host "$($script:failures) CHECK(S) FAILED" -ForegroundColor Red }
