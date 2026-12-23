<#
  ATS Phase 1 - API negative tests

  What it does
    Sends wrong, missing, too long and badly formatted input to every main API and checks that each one is refused
    with a clear 400/401/403/404 message, and never with a 500 server error. Also checks a few positive cases
    for the 22 Dec fixes (fresher CTC 0, names with dots and hyphens).

  Test data
    Creates one requisition "NEG Test <run tag>" with a few "NEG Test" candidates (example.com emails), and closes
    the requisition at the end. Existing demo records are only read. No SQL is used.

  How to run (Windows PowerShell 5.1 or the Visual Studio Package Manager Console)
    1. Start the backend:  dotnet run --project Ats.Api   (in "ATS - B_Phase 1")
    2. In another window:
         cd "C:\Users\ShivaniNandaKishore\Downloads\ATS_Backend\ATS - B_Phase 1\Tests\E2E"
         powershell -ExecutionPolicy Bypass -File .\Run-ApiNegative.ps1
    Results: Tests\E2E\output\negative-<run tag>.csv
#>
param([string]$Api = 'http://localhost:5001')

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Web.Extensions
$json = New-Object System.Web.Script.Serialization.JavaScriptSerializer
$json.MaxJsonLength = 67108864
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$tag = Get-Date -Format 'MMddHHmmss'
$results = New-Object System.Collections.ArrayList
$script:section = ''
$script:serverErrors = 0

function Section([string]$name) { $script:section = $name; Write-Host ''; Write-Host "== $name" -ForegroundColor Cyan }
function Check([string]$name, [bool]$ok, [string]$detail = '') {
    $null = $results.Add([pscustomobject]@{ Section = $script:section; Check = $name; Result = $(if ($ok) { 'PASS' } else { 'FAIL' }); Detail = $detail })
    if ($ok) { Write-Host "PASS  $name" -ForegroundColor Green } else { Write-Host "FAIL  $name  [$detail]" -ForegroundColor Red }
}
function Raw([string]$method, [string]$path, $user, $text = $null, [string]$contentType = 'application/json') {
    $req = [System.Net.HttpWebRequest]::Create($Api + $path)
    $req.Method = $method; $req.Accept = 'application/json'
    if ($user) { $req.Headers.Add('X-User-Id', [string]$user) }
    if ($null -ne $text) {
        $bytes = [System.Text.Encoding]::UTF8.GetBytes($text)
        $req.ContentType = $contentType; $req.ContentLength = $bytes.Length
        $s = $req.GetRequestStream(); $s.Write($bytes, 0, $bytes.Length); $s.Close()
    }
    try { $resp = $req.GetResponse() } catch [System.Net.WebException] { $resp = $_.Exception.Response; if (-not $resp) { throw } }
    $reader = New-Object System.IO.StreamReader($resp.GetResponseStream())
    $body = $reader.ReadToEnd(); $reader.Close()
    $status = [int]$resp.StatusCode; $resp.Close()
    if ($status -ge 500) { $script:serverErrors++ }
    $data = $null
    if ($body) { try { $data = $json.DeserializeObject($body) } catch { $data = $body } }
    return [pscustomobject]@{ Status = $status; Data = $data; Text = $body }
}
function Call([string]$method, [string]$path, $user, $body = $null) {
    $t = $null; if ($null -ne $body) { $t = $json.Serialize($body) }
    return Raw $method $path $user $t
}
function Merge([hashtable]$a, [hashtable]$b) { $c = @{}; foreach ($k in $a.Keys) { $c[$k] = $a[$k] }; foreach ($k in $b.Keys) { $c[$k] = $b[$k] }; return $c }
function Short($r) { $t = "$($r.Status) $($r.Text)"; if ($t.Length -gt 200) { return $t.Substring(0, 200) } return $t }
# Refused cleanly: a 4xx answer (never 2xx, never 5xx).
function Refused($r, [string]$field = '') { return ($r.Status -ge 400 -and $r.Status -lt 500 -and ((-not $field) -or ($r.Text -match $field))) }
function FutureSlot([int]$daysAhead, [int]$hour, [int]$minute) {
    $d = (Get-Date).Date.AddDays($daysAhead); while ($d.DayOfWeek -eq 'Sunday') { $d = $d.AddDays(1) }
    return $d.AddHours($hour).AddMinutes($minute)
}
function IsoLocal([datetime]$t) { return $t.ToString('yyyy-MM-ddTHH:mm:ss') }

Write-Host "ATS API negative tests  run $tag  against $Api" -ForegroundColor Yellow

# ---------------------------------------------------------------- setup
Section 'Setup'
$users = (Call GET '/api/dev/users' $null).Data
Check 'Backend answers' ($users.Count -gt 0) "is the backend running at $Api ?"
if (-not $users) { return }
$hr = [int](($users | Where-Object { $_.role -eq 'HR Manager' } | Select-Object -First 1).userId)
[int[]]$recs = @($users | Where-Object { $_.role -eq 'Recruiter' } | ForEach-Object { [int]$_.userId })
$rec = $recs[0]; $otherRec = $recs[1]
[int[]]$sources = @((Call GET '/api/candidate-sources' $rec).Data | ForEach-Object { [int]$_.sourceId })
[int[]]$panel = @((Call GET '/api/interview-panel' $hr).Data | ForEach-Object { [int]$_.interviewerId })

$jd = @{ title = "NEG Test $tag"; location = 'Hyderabad'; openings = 2; recruiterUserId = $rec; hireType = 'Internal'
         experienceRequired = '3-6 years'; qualification = 'B.Tech'; budgetRange = '10-14 LPA'; noticePeriod = '30 days'
         keySkills = 'C#, .NET, SQL'; responsibilities = 'Build and maintain services.' }
$r = Call POST '/api/job-descriptions' $rec $jd
Check 'Test requisition created' ($r.Status -in 200, 201) (Short $r)
$reqId = [int]$r.Data.requisitionId

$n = 0
function Profile([hashtable]$override = @{}) {
    $script:n++
    $mobile = [string]('9' + $tag.Substring(2, 7) + ('{0:D2}' -f $script:n))
    $b = @{ fullName = 'NEG Test Candidate'; mobile = $mobile; email = "neg.$tag.$($script:n)@example.com"; experienceYrs = 4; ctcLpa = 8.5
            expectedCtcLpa = 11; noticePeriod = '30 days'; location = 'Hyderabad'; qualification = 'B.Tech'; currentCompany = 'Example Labs'
            sourceId = $sources[0]; relevantExperienceYrs = 3; primarySkills = 'C#'; secondarySkills = 'SQL'; preferredLocation = 'Hyderabad'; yearOfPassing = 2018 }
    foreach ($k in $override.Keys) { $b[$k] = $override[$k] }
    return Call POST "/api/requisitions/$reqId/profiles" $rec $b
}

# ---------------------------------------------------------------- 1. access
Section 'Access and headers'
Check 'No X-User-Id -> 401 (requisitions)' ((Call GET '/api/requisitions' $null).Status -eq 401)
Check 'No X-User-Id -> 401 (screening)' ((Call GET '/api/SCreenCalling' $null).Status -eq 401)
Check 'X-User-Id "abc" -> 401' ((Call GET '/api/requisitions' 'abc').Status -eq 401)
Check 'X-User-Id 0 -> 401' ((Call GET '/api/requisitions' 0).Status -eq 401)
Check 'Unknown user 99999 -> 401' ((Call GET '/api/requisitions' 99999).Status -eq 401)
$r = Call GET "/api/requisitions/$reqId" $otherRec
Check 'Another recruiter cannot open this requisition (403/404)' ($r.Status -in 403, 404) (Short $r)
$r = Call PUT '/api/kpis/targets' $rec @{ targets = @(@{ recruiterUserId = $rec; kpiCode = 'CALLS'; targetValue = 10 }) }
Check 'A recruiter cannot set KPI targets (403)' ($r.Status -in 401, 403) (Short $r)
$r = Call GET '/api/requisitions/999999' $hr
Check 'Unknown requisition -> 404' ($r.Status -eq 404) (Short $r)
$r = Call GET '/api/interviews/999999' $hr
Check 'Unknown interview -> 404' ($r.Status -eq 404) (Short $r)

# ---------------------------------------------------------------- 2. malformed requests
Section 'Malformed requests'
$r = Raw POST '/api/job-descriptions' $rec '{ "title": "x", '
Check 'Broken JSON -> 400, not 500' ($r.Status -eq 400) (Short $r)
$r = Raw POST '/api/job-descriptions' $rec ''
Check 'Empty body -> 400/415, not 500' ($r.Status -in 400, 415) (Short $r)
$r = Raw POST '/api/job-descriptions' $rec 'title=x' 'text/plain'
Check 'Wrong content type -> 415/400' ($r.Status -in 400, 415) (Short $r)
$r = Call POST '/api/job-descriptions' $rec (Merge $jd @{ openings = 'abc' })
Check 'Openings as text -> 400' (Refused $r) (Short $r)
$r = Call PUT '/api/SCreenCalling' $rec @{ applicationId = 'x'; callStatusId = 2; screeningStatusId = 1 }
Check 'Screening with applicationId "x" -> 400' (Refused $r) (Short $r)

# ---------------------------------------------------------------- 3. requisition and JD
Section 'Requisition and JD'
foreach ($case in @(
    @{ n = 'Title only spaces'; o = @{ title = '   ' }; f = 'title' },
    @{ n = 'Title 151 characters'; o = @{ title = ('T' * 151) }; f = 'title' },
    @{ n = 'Location 101 characters'; o = @{ location = ('L' * 101) }; f = 'location' },
    @{ n = 'Location missing'; o = @{ location = '' }; f = 'location' },
    @{ n = 'Openings -1'; o = @{ openings = -1 }; f = 'openings' },
    @{ n = 'Openings 1000'; o = @{ openings = 1000 }; f = 'openings' },
    @{ n = 'Hire type "Foo"'; o = @{ hireType = 'Foo' }; f = 'hireType' },
    @{ n = 'Client name 151 characters'; o = @{ hireType = 'Client'; clientName = ('C' * 151) }; f = 'clientName' },
    @{ n = 'Budget 51 characters'; o = @{ budgetRange = ('9' * 51) }; f = 'budget' },
    @{ n = 'Key skills 1001 characters'; o = @{ keySkills = ('k' * 1001) }; f = 'keySkills' },
    @{ n = 'Responsibilities 4001 characters'; o = @{ responsibilities = ('r' * 4001) }; f = 'responsibilities' },
    @{ n = 'Recruiter 99999'; o = @{ recruiterUserId = 99999 }; f = '' })) {
    $r = Call POST '/api/job-descriptions' $hr (Merge $jd $case.o)
    Check "$($case.n) -> 400" (Refused $r $case.f) (Short $r)
}
$r = Call PATCH "/api/requisitions/$reqId/status" $rec @{ status = 'Deleted' }
Check 'Status "Deleted" -> 400' (Refused $r) (Short $r)
$r = Call PUT "/api/requisitions/$reqId" $rec @{ title = "NEG Test $tag"; location = 'Hyderabad'; openings = 0 }
Check 'Edit with openings 0 -> 400' (Refused $r) (Short $r)
# Text rules (agreed 22 Dec): no symbol-only text, no < or >, locations letters/spaces/commas/dots/hyphens, budget and experience need a number.
$textCases = @(
    @{ name = "Role name '@@@###'"; body = @{ title = '@@@###' }; field = 'title' },
    @{ name = "Role name '12345'"; body = @{ title = '12345' }; field = 'title' },
    @{ name = "Role name '<script>alert(1)</script>'"; body = @{ title = '<script>alert(1)</script>' }; field = 'title' },
    @{ name = "Location '@@@'"; body = @{ location = '@@@' }; field = 'location' },
    @{ name = "Location 'Pune/Remote'"; body = @{ location = 'Pune/Remote' }; field = 'location' },
    @{ name = "Client name '###' (client hire)"; body = @{ hireType = 'Client'; clientName = '###' }; field = 'clientName' },
    @{ name = "Qualification '...'"; body = @{ qualification = '...' }; field = 'qualification' },
    @{ name = "Experience 'Senior' (no number)"; body = @{ experienceRequired = 'Senior' }; field = 'experience' },
    @{ name = "Budget 'Negotiable' (no number)"; body = @{ budgetRange = 'Negotiable' }; field = 'budget' },
    @{ name = "Notice period '---'"; body = @{ noticePeriod = '---' }; field = 'notice' },
    @{ name = "Key skills '<b>C#</b>'"; body = @{ keySkills = '<b>C#</b>' }; field = 'keySkills' }
)
foreach ($c in $textCases) {
    $r = Call POST '/api/job-descriptions' $hr (Merge $jd $c.body)
    Check "$($c.name) -> 400" (Refused $r $c.field) (Short $r)
    if ($r.Status -in 200, 201) { $null = Call PATCH "/api/requisitions/$($r.Data.requisitionId)/status" $hr @{ status = 'Closed' } }
}
$r = Call POST '/api/job-descriptions' $hr (Merge $jd @{ title = '.NET Developer (C#)'; location = 'Hyderabad, Telangana'; qualification = 'B.Tech / MBA (HR)'; noticePeriod = 'Immediate' })
Check 'Normal text with dots, commas and brackets -> accepted' ($r.Status -in 200, 201) (Short $r)
if ($r.Status -in 200, 201) { $null = Call PATCH "/api/requisitions/$($r.Data.requisitionId)/status" $hr @{ status = 'Closed' } }
$r = Call PUT "/api/requisitions/$reqId" $rec @{ title = '@@@'; location = 'Hyderabad'; openings = 2 }
Check "Edit with role name '@@@' -> 400" (Refused $r 'title') (Short $r)

# ---------------------------------------------------------------- 4. candidate profile
Section 'Candidate profile'
foreach ($nm in @('Ravi@Kumar', 'Ravi123', '#Ravi', 'Ravi_Kumar', "D'Souza", 'R', '-Ravi', '<b>Ravi</b>', ('N' * 101), '   ')) {
    $r = Profile @{ fullName = $nm }
    $show = $nm; if ($show.Length -gt 20) { $show = $show.Substring(0, 20) + '...' }
    Check "Name '$show' -> 400" (Refused $r 'fullName') (Short $r)
}
foreach ($nm in @('R. Kumar', 'Anne-Marie Joseph')) {
    $r = Profile @{ fullName = $nm }
    Check "Name '$nm' -> accepted" ($r.Status -in 200, 201) (Short $r)
}
foreach ($m in @('12345', '5123456789', '98480123456', 'abcdefghij', '')) {
    $r = Profile @{ mobile = $m }
    Check "Mobile '$m' -> 400" (Refused $r 'mobile') (Short $r)
}
foreach ($e in @('ravi', 'ravi@', 'ravi@x', 'ravi@x..com', '.ravi@x.com', 'ra vi@x.com', 'ravi@x.c', ('a' * 250 + '@x.com'))) {
    $show = $e; if ($show.Length -gt 20) { $show = $show.Substring(0, 20) + '...' }
    $r = Profile @{ email = $e }
    Check "Email '$show' -> 400" (Refused $r 'email') (Short $r)
}
# Last working day (HR, 23 Dec): required with "In notice period", today up to 6 months ahead
$r = Profile @{ noticePeriod = 'In notice period' }; Check 'In notice period without the last working day -> 400' (Refused $r 'lastWorkingDay') (Short $r)
$r = Profile @{ noticePeriod = 'In notice period'; lastWorkingDay = (Get-Date).AddDays(-1).ToString('yyyy-MM-dd') }; Check 'Last working day in the past -> 400' (Refused $r 'lastWorkingDay') (Short $r)
$r = Profile @{ noticePeriod = 'In notice period'; lastWorkingDay = (Get-Date).AddDays(200).ToString('yyyy-MM-dd') }; Check 'Last working day more than 6 months ahead -> 400' (Refused $r 'lastWorkingDay') (Short $r)
foreach ($x in @(-1, 61)) { $r = Profile @{ experienceYrs = $x }; Check "Experience $x -> 400" (Refused $r 'experience') (Short $r) }
$r = Profile @{ experienceYrs = $null }; Check 'Experience missing -> 400' (Refused $r 'experience') (Short $r)
$r = Profile @{ experienceYrs = 0; ctcLpa = 0; relevantExperienceYrs = 0 }
Check 'Fresher (experience 0) with CTC 0 -> accepted' ($r.Status -in 200, 201) (Short $r)
$r = Profile @{ experienceYrs = 0; ctcLpa = $null; relevantExperienceYrs = 0 }
Check 'Fresher with no CTC -> accepted' ($r.Status -in 200, 201) (Short $r)
$r = Profile @{ experienceYrs = 2; ctcLpa = 0 }; Check 'Experience 2 with CTC 0 -> 400' (Refused $r 'ctc') (Short $r)
$r = Profile @{ experienceYrs = 2; ctcLpa = $null }; Check 'Experience 2 with no CTC -> 400' (Refused $r 'ctc') (Short $r)
$r = Profile @{ ctcLpa = -5 }; Check 'CTC -5 -> 400' (Refused $r 'ctc') (Short $r)
$r = Profile @{ ctcLpa = 10000 }; Check 'CTC 10000 -> 400' (Refused $r 'ctc') (Short $r)
$r = Profile @{ expectedCtcLpa = 0 }; Check 'Expected CTC 0 -> 400' (Refused $r 'expected') (Short $r)
$r = Profile @{ relevantExperienceYrs = 9 }; Check 'Relevant experience above total -> 400' (Refused $r 'relevant') (Short $r)
$p = Profile @{}
$dupMobile = $null; if ($p.Status -in 200, 201) { $dupMobile = '9' + $tag.Substring(2, 7) + ('{0:D2}' -f $script:n) }
$r = Profile @{ alternateMobile = '9' + $tag.Substring(2, 7) + ('{0:D2}' -f ($script:n + 1)) ; mobile = '9' + $tag.Substring(2, 7) + ('{0:D2}' -f ($script:n + 1)) }
Check 'Alternate number same as mobile -> 400' (Refused $r 'alternate') (Short $r)
foreach ($y in @(1960, 2100)) { $r = Profile @{ yearOfPassing = $y }; Check "Year of passing $y -> 400" (Refused $r 'year') (Short $r) }
$r = Profile @{ sourceId = 250 }; Check 'Unknown source 250 -> 400' (Refused $r 'source') (Short $r)
if ($dupMobile) { $r = Profile @{ mobile = $dupMobile }; Check 'Duplicate mobile -> 400/409' ($r.Status -in 400, 409) (Short $r) }
$r = Call POST '/api/requisitions/999999/profiles' $rec @{ fullName = 'NEG Test'; mobile = '9876501234'; email = "x.$tag@example.com"; experienceYrs = 0; sourceId = $sources[0] }
Check 'Add to unknown requisition -> 404' ($r.Status -eq 404) (Short $r)
foreach ($t in @(@{ location = '@@@' }, @{ preferredLocation = 'Pune/Remote' }, @{ qualification = '###' }, @{ currentCompany = '<script>' }, @{ noticePeriod = '---' }, @{ primarySkills = '123' })) {
    $field = @($t.Keys)[0]
    $r = Profile $t
    Check "Candidate $field '$($t[$field])' -> 400" (Refused $r $field) (Short $r)
}
$r = Profile @{ location = 'Hyderabad, Telangana'; currentCompany = 'Acme Pvt. Ltd.'; noticePeriod = '30' }
Check 'Candidate with normal location, company and notice -> accepted' ($r.Status -in 200, 201) (Short $r)

# ---------------------------------------------------------------- 5. screening
Section 'Screening and calling'
$a = Profile @{ fullName = 'NEG Test Screening' }
$appId = 0; if ($a.Data) { $appId = [int]$a.Data.applicationId }
function Scr([hashtable]$b) { return Call PUT '/api/SCreenCalling' $rec (Merge @{ applicationId = $appId; callStatusId = 2; screeningStatusId = 1; remark = 'ok' } $b) }
$r = Scr @{ applicationId = 999999 }; Check 'Unknown application -> 400/404' (Refused $r) (Short $r)
$r = Scr @{ callStatusId = 99 }; Check 'Call status 99 -> 400' (Refused $r) (Short $r)
$r = Scr @{ screeningStatusId = 99 }; Check 'Screening status 99 -> 400' (Refused $r) (Short $r)
$r = Scr @{ callStatusId = 3; screeningStatusId = 2 }; Check 'Shortlist after Not reachable -> 400' (Refused $r 'connected') (Short $r)
$r = Scr @{ callStatusId = 4 }; Check 'Call back without a time -> 400' (Refused $r 'call') (Short $r)
$r = Scr @{ callStatusId = 4; callbackAt = (IsoLocal (Get-Date).AddDays(-1)) }; Check 'Call back in the past -> 400' (Refused $r 'future') (Short $r)
$r = Scr @{ remark = ('x' * 1001) }; Check 'Remark 1001 characters -> 400 (not 500)' (Refused $r 'remark') (Short $r)
$r = Scr @{ remark = ('x' * 200000) }; Check 'Remark of 200 000 characters -> 400/413 (not 500)' ($r.Status -in 400, 413) "$($r.Status)"
$r = Call PUT '/api/SCreenCalling' $otherRec @{ applicationId = $appId; callStatusId = 2; screeningStatusId = 1 }
Check "Another recruiter cannot screen this candidate (403/404)" ($r.Status -in 403, 404) (Short $r)

# ---------------------------------------------------------------- 6. interviews
Section 'Interviews'
$r = Call POST '/api/interviews' $rec @{ applicationId = $appId; stageId = 4; roundType = 'Technical'; durationMin = 45; scheduledAt = (IsoLocal (FutureSlot 3 11 0)); mode = 'Online'; platform = 'Microsoft Teams'; meetingLink = 'https://teams.microsoft.com/l/x'; interviewerIds = @($panel[0]) }
Check 'Booking a candidate who is not shortlisted -> 400' (Refused $r 'shortlisted') (Short $r)
$null = Scr @{ callStatusId = 2; screeningStatusId = 2 }
# A different day and hour each run, so an interview left over from an earlier run does not clash with the panel.
$slotSeed = [int]$tag.Substring(6, 4)
$bookAt = FutureSlot (10 + $slotSeed % 40) (10 + $slotSeed % 6) 0
$base = @{ applicationId = $appId; stageId = 4; roundType = 'Technical'; durationMin = 45; scheduledAt = (IsoLocal $bookAt); mode = 'Online'
           platform = 'Microsoft Teams'; meetingLink = 'https://teams.microsoft.com/l/meetup-join/neg'; interviewerIds = @($panel[0], $panel[1]); moveToInterviewScheduled = $true }
$sun = (Get-Date).Date.AddDays(1); while ($sun.DayOfWeek -ne 'Sunday') { $sun = $sun.AddDays(1) }
foreach ($case in @(
    @{ n = 'Round 99'; o = @{ stageId = 99 }; f = 'stage' },
    @{ n = 'Client Round 1 on an in-house requisition'; o = @{ stageId = 12; roundType = 'Client' }; f = 'client-hire' },
    @{ n = 'Duration 10 minutes'; o = @{ durationMin = 10 }; f = 'duration' },
    @{ n = 'Duration 300 minutes'; o = @{ durationMin = 300 }; f = 'duration' },
    @{ n = 'On a Sunday'; o = @{ scheduledAt = (IsoLocal $sun.AddHours(11)) }; f = 'Sunday' },
    @{ n = 'At 08:00'; o = @{ scheduledAt = (IsoLocal (FutureSlot 3 8 0)) }; f = '09:00' },
    @{ n = 'At 19:30'; o = @{ scheduledAt = (IsoLocal (FutureSlot 3 19 30)) }; f = '09:00' },
    @{ n = 'In the past'; o = @{ scheduledAt = (IsoLocal (Get-Date).AddDays(-2)) }; f = '' },
    @{ n = 'No panel'; o = @{ interviewerIds = @() }; f = 'panel' },
    @{ n = 'Six panel members'; o = @{ interviewerIds = [int[]]@($panel[0..5]) }; f = 'panel' },
    @{ n = 'Unknown panel member'; o = @{ interviewerIds = @(99999) }; f = 'panel' },
    @{ n = 'Mode "Fax"'; o = @{ mode = 'Fax' }; f = 'mode' },
    @{ n = 'Meeting link "abcdefgh"'; o = @{ meetingLink = 'abcdefgh' }; f = 'meetingLink' },
    @{ n = 'Meeting link "javascript:alert(1)"'; o = @{ meetingLink = 'javascript:alert(1)' }; f = 'meetingLink' },
    @{ n = 'Telephonic with number 12345'; o = @{ mode = 'Telephonic'; contactPhone = '12345' }; f = 'contactPhone' },
    @{ n = 'Offline without location'; o = @{ mode = 'Offline'; location = '' }; f = 'location' },
    @{ n = 'Round type missing'; o = @{ roundType = '' }; f = 'roundType' })) {
    if ($case.n -eq 'Six panel members' -and $panel.Count -lt 6) { continue }
    $r = Call POST '/api/interviews' $rec (Merge $base $case.o)
    Check "Booking: $($case.n) -> 400" (Refused $r $case.f) (Short $r)
}
$r = Call POST '/api/interviews' $rec $base
Check 'Valid booking -> 201' ($r.Status -in 200, 201) (Short $r)
$iv = 0; if ($r.Data) { $iv = [int]$r.Data.interviewId }
$r = Call POST '/api/interviews' $rec $base
Check 'Booking the same round again -> 400' (Refused $r) (Short $r)
if ($iv) {
    $r = Call PUT "/api/interviews/$iv/scorecards/$($panel[0])" $rec @{ ratings = @(); overallRating = 4; recommendation = 'Recommend'; strengths = 'Good answers'; comments = 'Strong candidate overall, recommended.' }
    Check 'Scorecard before the interview ends -> 400' (Refused $r 'ended') (Short $r)
    $r = Call POST "/api/interviews/$iv/reschedule" $rec @{ scheduledAt = (IsoLocal (FutureSlot 4 12 0)); durationMin = 45; reason = '' }
    Check 'Reschedule without a reason -> 400' (Refused $r 'reason') (Short $r)
    $r = Call POST "/api/interviews/$iv/reschedule" $rec @{ scheduledAt = (IsoLocal (FutureSlot 4 12 0)); durationMin = 45; reason = ('r' * 600) }
    Check 'Reschedule with a 600-character reason -> 400' (Refused $r 'reason') (Short $r)
    $r = Call POST "/api/interviews/$iv/cancel" $rec @{ reason = "Candidate did not join"; noShow = $true }
    Check 'No-show before the start time -> 400/404' (Refused $r) (Short $r)
    $r = Call POST "/api/interviews/$iv/cancel" $rec @{ reason = 'Candidate unavailable' }
    Check 'Cancel the test interview -> 200' ($r.Status -in 200, 204) (Short $r)
    $r = Call POST "/api/interviews/$iv/cancel" $rec @{ reason = 'Again' }
    Check 'Cancel it a second time -> 400' (Refused $r) (Short $r)
}

# ---------------------------------------------------------------- 7. pipeline
Section 'Pipeline stage moves'
$r = Call PATCH '/api/pipeline/stage' $rec @{ applicationIds = @(); stageId = 10 }; Check 'No candidates selected -> 400' (Refused $r) (Short $r)
$r = Call PATCH '/api/pipeline/stage' $rec @{ applicationIds = @($appId); stageId = 99 }; Check 'Stage 99 -> 400' (Refused $r) (Short $r)
$r = Call PATCH '/api/pipeline/stage' $rec @{ applicationIds = @($appId); stageId = 1 }; Check 'Recruiter moving a candidate back -> 400/403' (Refused $r) (Short $r)
$r = Call PATCH '/api/pipeline/stage' $rec @{ applicationIds = @($appId); stageId = 9 }; Check 'Skipping stages (straight to Joined) -> 400' (Refused $r) (Short $r)
$r = Call PATCH '/api/pipeline/stage' $hr @{ applicationIds = @($appId); stageId = 9 }; Check 'HR Manager skipping stages -> 400' (Refused $r) (Short $r)
$r = Call PATCH '/api/pipeline/stage' $hr @{ applicationIds = @($appId); stageId = 11; clientName = 'Wipro' }; Check 'In-house requisition: Client Submitted refused, even for the HR Manager -> 400' (Refused $r 'client-hire') (Short $r)
$r = Call PATCH '/api/pipeline/stage' $rec @{ applicationIds = @(1..501); stageId = 10 }; Check 'More than the bulk limit -> 400' (Refused $r) (Short $r)

# ---------------------------------------------------------------- 8. KPIs and reports
Section 'KPIs and reports'
$r = Call PUT '/api/kpis/targets' $hr @{ targets = @() }; Check 'No targets -> 400' (Refused $r) (Short $r)
$r = Call PUT '/api/kpis/targets' $hr @{ targets = @(@{ recruiterUserId = $rec; kpiCode = 'CONNECT_RATE'; targetValue = 150 }) }; Check 'Connect rate 150 -> 400' (Refused $r) (Short $r)
$r = Call PUT '/api/kpis/targets' $hr @{ targets = @(@{ recruiterUserId = $rec; kpiCode = 'CALLS'; targetValue = -1 }) }; Check 'Target -1 -> 400' (Refused $r) (Short $r)
$r = Call PUT '/api/kpis/targets' $hr @{ targets = @(@{ recruiterUserId = $rec; kpiCode = 'XYZ'; targetValue = 5 }) }; Check 'Unknown KPI code -> 400' (Refused $r) (Short $r)
$r = Call GET '/api/reports?from=2026-12-31&to=2026-01-01' $hr; Check 'Report with From after To -> 400' (Refused $r) (Short $r)
$r = Call GET '/api/reports?from=notadate&to=2026-01-01' $hr; Check 'Report with an invalid date -> 400' (Refused $r) (Short $r)

# ---------------------------------------------------------------- 9. clean-up and summary
Section 'Clean-up'
$r = Call PATCH "/api/requisitions/$reqId/status" $hr @{ status = 'Closed' }
Check 'Test requisition closed' ($r.Status -in 200, 204) (Short $r)
Check 'No request answered with a 500 server error' ($script:serverErrors -eq 0) "$($script:serverErrors) answers were 500 or higher"

$outDir = Join-Path $here 'output'
if (-not (Test-Path $outDir)) { New-Item -ItemType Directory -Path $outDir | Out-Null }
$csv = Join-Path $outDir "negative-$tag.csv"
$results | Export-Csv -NoTypeInformation -Path $csv -Encoding UTF8
$pass = @($results | Where-Object { $_.Result -eq 'PASS' }).Count
$fail = @($results | Where-Object { $_.Result -eq 'FAIL' }).Count
Write-Host ''
Write-Host "Done: $pass passed, $fail failed. Results: $csv" -ForegroundColor Yellow
