<#
  ATS Phase 1 - API end-to-end test (testing branch ATS_Phase1_E2E_Testing)

  What it does
    Drives the real backend (http://localhost:5001) as the HR Manager and as recruiters, through the whole hiring
    journey and the "must be refused" cases, then checks the database rows with SQL. Prints PASS / FAIL per check and
    writes a CSV of the results next to this script.

  Test data
    Creates its own candidates, named "Etoe Test <run tag in letters>" with example.com emails, on one new requisition titled
    "E2E Test <run tag>". Existing demo records are only read. At the end the test requisition is closed.
    One test-only SQL change: it moves the start time of the interviews it booked itself into the past, so scorecards
    can be recorded (scorecards open only after an interview ends). Nothing else is written with SQL.

  How to run (Windows PowerShell 5.1 or the Visual Studio Package Manager Console)
    1. Start the backend from the testing branch:  dotnet run --project Ats.Api   (in "ATS - B_Phase 1")
    2. In another window:
         cd "C:\Users\ShivaniNandaKishore\Downloads\ATS_Backend\ATS - B_Phase 1\Tests\E2E"
         powershell -ExecutionPolicy Bypass -File .\Run-ApiE2E.ps1
       Options: -Api http://localhost:5001   -ConnectionString "<SQL connection string>"
       By default the connection string is read from Ats.Api\appsettings.Development.json.
#>
param(
    [string]$Api = 'http://localhost:5001',
    [string]$ConnectionString = ''
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Web.Extensions
$json = New-Object System.Web.Script.Serialization.JavaScriptSerializer
$json.MaxJsonLength = 67108864

# ---------------------------------------------------------------- setup
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
if (-not $ConnectionString) {
    $settings = Join-Path $here '..\..\Ats.Api\appsettings.Development.json'
    $ConnectionString = (Get-Content $settings -Raw | ConvertFrom-Json).ConnectionStrings.Ats
}
$tag = Get-Date -Format 'MMddHHmmss'
$results = New-Object System.Collections.ArrayList
$script:section = ''

function Section([string]$name) { $script:section = $name; Write-Host ''; Write-Host "== $name" -ForegroundColor Cyan }

function Check([string]$name, [bool]$ok, [string]$detail = '') {
    $null = $results.Add([pscustomobject]@{ Section = $script:section; Check = $name; Result = $(if ($ok) { 'PASS' } else { 'FAIL' }); Detail = $detail })
    if ($ok) { Write-Host "PASS  $name" -ForegroundColor Green }
    else { Write-Host "FAIL  $name  [$detail]" -ForegroundColor Red }
}

function Call([string]$method, [string]$path, $user, $body = $null) {
    $req = [System.Net.HttpWebRequest]::Create($Api + $path)
    $req.Method = $method
    $req.Accept = 'application/json'
    if ($user) { $req.Headers.Add('X-User-Id', [string]$user) }
    if ($null -ne $body) {
        $bytes = [System.Text.Encoding]::UTF8.GetBytes($json.Serialize($body))
        $req.ContentType = 'application/json'
        $req.ContentLength = $bytes.Length
        $s = $req.GetRequestStream(); $s.Write($bytes, 0, $bytes.Length); $s.Close()
    }
    try { $resp = $req.GetResponse() } catch [System.Net.WebException] { $resp = $_.Exception.Response; if (-not $resp) { throw } }
    $reader = New-Object System.IO.StreamReader($resp.GetResponseStream())
    $text = $reader.ReadToEnd(); $reader.Close()
    $status = [int]$resp.StatusCode; $resp.Close()
    $data = $null
    if ($text) { try { $data = $json.DeserializeObject($text) } catch { $data = $text } }
    return [pscustomobject]@{ Status = $status; Data = $data; Text = $text }
}

function Sql([string]$query, [hashtable]$params = @{}) {
    $cn = New-Object System.Data.SqlClient.SqlConnection $ConnectionString
    $cn.Open()
    try {
        $cmd = $cn.CreateCommand(); $cmd.CommandText = $query
        foreach ($k in $params.Keys) { $null = $cmd.Parameters.AddWithValue("@$k", $params[$k]) }
        $t = New-Object System.Data.DataTable
        $t.Load($cmd.ExecuteReader())
        return , $t
    } finally { $cn.Close() }
}
function SqlValue([string]$query, [hashtable]$params = @{}) { $t = Sql $query $params; if ($t.Rows.Count) { return $t.Rows[0][0] } return $null }

function Merge([hashtable]$a, [hashtable]$b) { $c = @{}; foreach ($k in $a.Keys) { $c[$k] = $a[$k] }; foreach ($k in $b.Keys) { $c[$k] = $b[$k] }; return $c }
function ErrText($r) { if ($r.Text.Length -gt 220) { return $r.Text.Substring(0, 220) } return $r.Text }

# Next working day (Mon-Sat) at least $daysAhead days from today, at the given time.
function FutureSlot([int]$daysAhead, [int]$hour, [int]$minute) {
    $d = (Get-Date).Date.AddDays($daysAhead)
    while ($d.DayOfWeek -eq 'Sunday') { $d = $d.AddDays(1) }
    return $d.AddHours($hour).AddMinutes($minute)
}
# The same time on the next working day if $t falls on a Sunday.
function WorkDay([datetime]$t) { while ($t.DayOfWeek -eq 'Sunday') { $t = $t.AddDays(1) }; return $t }
function IsoLocal([datetime]$t) { return $t.ToString('yyyy-MM-ddTHH:mm:ss') }
# Candidate names may hold only letters, spaces, dots and hyphens, so digits are spelled as letters (0 = A ... 9 = J).
function Letters([string]$s) { return -join ($s.ToCharArray() | ForEach-Object { if ($_ -match '\d') { [char](65 + [int][string]$_) } else { $_ } }) }

# Test-only: move an interview this script booked into the past so scorecards open.
function MoveIntoPast([int]$interviewId, [int]$daysBack) {
    $d = (Get-Date).Date.AddDays(-$daysBack)
    while ($d.DayOfWeek -eq 'Sunday') { $d = $d.AddDays(-1) }
    $null = Sql 'UPDATE dbo.Interviews SET ScheduledAt = @at WHERE InterviewId = @id' @{ at = $d.AddHours(11); id = $interviewId }
}

function Scorecard([int]$interviewId, [int]$interviewerId, [string]$recommendation, $user, [hashtable]$override = @{}) {
    $iv = (Call GET "/api/interviews/$interviewId" $user).Data
    $crit = (Call GET ("/api/interviews/criteria?roundType=" + [uri]::EscapeDataString($iv.roundType) + "&applicationId=$($iv.applicationId)") $user).Data
    $ratings = @(); foreach ($c in $crit) { $ratings += @{ criterion = $c.name; rating = 4 } }
    $body = @{ ratings = $ratings; overallRating = 4; recommendation = $recommendation; strengths = 'Clear answers and good examples.'; improvements = ''; comments = 'E2E test scorecard: consistent performance across the round.' }
    foreach ($k in $override.Keys) { $body[$k] = $override[$k] }
    return Call PUT "/api/interviews/$interviewId/scorecards/$interviewerId" $user $body
}

function NewProfile([int]$reqId, [string]$suffix, $user) {
    $mobile = '9' + $tag.Substring(1) ; $mobile = $mobile.Substring(0, 8) + $suffix
    $body = @{ fullName = "Etoe Test $(Letters $tag) $(Letters $suffix)"; mobile = $mobile; email = "e2e.$tag.$suffix@example.com"; experienceYrs = 4; ctcLpa = 8.5
               expectedCtcLpa = 11; noticePeriod = '30 days'; location = 'Hyderabad'; qualification = 'B.Tech'; currentCompany = 'Example Labs'
               sourceId = $sources[0]; relevantExperienceYrs = 3; primarySkills = 'C#, .NET'; secondarySkills = 'SQL'; preferredLocation = 'Hyderabad'; yearOfPassing = 2018 }
    return Call POST "/api/requisitions/$reqId/profiles" $user $body
}

function Screen([int]$appId, [int]$call, [int]$screening, [string]$remark, $user, $callbackAt = $null) {
    $b = @{ applicationId = $appId; callStatusId = $call; screeningStatusId = $screening; remark = $remark }
    if ($callbackAt) { $b.callbackAt = IsoLocal $callbackAt }
    return Call PUT '/api/SCreenCalling' $user $b
}

function MoveStage([int[]]$appIds, [int]$stageId, $user, [string]$client = $null) {
    $b = @{ applicationIds = $appIds; stageId = $stageId }
    if ($client) { $b.clientName = $client }
    return Call PATCH '/api/pipeline/stage' $user $b
}

function Book([int]$appId, [int]$stageId, [datetime]$at, [int[]]$panel, $user, [hashtable]$override = @{}) {
    $types = @{ 4 = 'Technical'; 12 = 'Client'; 5 = 'Managerial'; 13 = 'Client'; 6 = 'HR' }
    $b = @{ applicationId = $appId; stageId = $stageId; roundType = $types[$stageId]; durationMin = 45; scheduledAt = (IsoLocal $at)
            mode = 'Online'; platform = 'Microsoft Teams'; meetingLink = 'https://teams.microsoft.com/l/meetup-join/e2e-test'; interviewerIds = $panel; moveToInterviewScheduled = $true }
    foreach ($k in $override.Keys) { $b[$k] = $override[$k] }
    return Call POST '/api/interviews' $user $b
}

Write-Host "ATS API end-to-end test  run $tag  against $Api" -ForegroundColor Yellow

# ---------------------------------------------------------------- 0. users and connectivity
Section 'Setup'
$users = (Call GET '/api/dev/users' $null).Data
Check 'Backend answers and lists the dev users' ($users.Count -gt 0) "is the backend running at $Api ?"
if (-not $users) { return }
$hr = ($users | Where-Object { $_.role -eq 'HR Manager' } | Select-Object -First 1).userId
$recs = @($users | Where-Object { $_.role -eq 'Recruiter' } | ForEach-Object { $_.userId })
$rec = $recs[0]; $otherRec = $recs[1]
Check 'There is one HR Manager and at least two recruiters' (($hr -gt 0) -and ($recs.Count -ge 2)) "hr=$hr recruiters=$($recs -join ',')"
Check 'Database is reachable with the configured connection string' ((SqlValue 'SELECT DB_NAME()') -ne $null)
Check 'Script 12 has run (13 pipeline stages, incl. Client Round 1)' ((SqlValue 'SELECT COUNT(*) FROM dbo.PipelineStages') -eq 13)
Check 'Script 13 has run (interview status Held allowed)' ((SqlValue "SELECT COUNT(*) FROM sys.check_constraints WHERE name = 'CK_Interviews_Status' AND definition LIKE '%Held%'") -eq 1)
Check 'Script 14 has run (nobody left at Schedule Interview)' ((SqlValue 'SELECT COUNT(*) FROM dbo.CandidateApplications WHERE StageId = 2') -eq 0)
Check 'Script 20 has run (Candidates.LastWorkingDay exists)' ((SqlValue "SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Candidates') AND name = 'LastWorkingDay'") -eq 1)
Check 'Script 16 has run (CandidateApplications.SubmittedToClient exists)' ((SqlValue "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'CandidateApplications' AND COLUMN_NAME = 'SubmittedToClient'") -eq 1)
Check 'Script 11 has run (Candidates.PrimarySkills exists)' ((SqlValue "SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Candidates') AND name = 'PrimarySkills'") -eq 1)
$sources = @((Call GET '/api/candidate-sources' $rec).Data | ForEach-Object { $_.sourceId })
$panel = @((Call GET '/api/interview-panel' $hr).Data | ForEach-Object { $_.interviewerId })
Check 'Interview panel has at least two interviewers' ($panel.Count -ge 2)

# ---------------------------------------------------------------- 1. sign-in and access
Section 'Sign-in and access rules'
Check 'No user header -> 401 on /api/auth/me' ((Call GET '/api/auth/me' $null).Status -eq 401)
Check 'Unknown user id -> 401' ((Call GET '/api/auth/me' 99999).Status -eq 401)
$me = (Call GET '/api/auth/me' $hr).Data
Check 'HR user signs in as HR Manager' ($me.role -eq 'HR Manager' -or $me.roleCode -eq 'HR_MANAGER') (ErrText (Call GET '/api/auth/me' $hr))
$r = Call GET '/api/SCreenCalling' $null
Check 'No user header -> 401 on Screening & calling list' ($r.Status -eq 401) "got $($r.Status)"
$r = Call PUT '/api/SCreenCalling' $null @{ applicationId = 1; callStatusId = 2; screeningStatusId = 1 }
Check 'No user header -> 401 on Screening & calling save' ($r.Status -eq 401) "got $($r.Status)"
$myReqs = (Call GET '/api/requisitions' $rec).Data
Check 'Recruiter sees only own requisitions' (@($myReqs | Where-Object { $_.recruiterUserId -ne $rec }).Count -eq 0)
$otherReq = @((Call GET '/api/requisitions' $hr).Data | Where-Object { $_.recruiterUserId -eq $otherRec })[0]
if ($otherReq) {
    $r = Call GET "/api/requisitions/$($otherReq.requisitionId)" $rec
    Check "Recruiter cannot open another recruiter's requisition by id (403/404)" ($r.Status -in 403, 404) "got $($r.Status)"
    $r = Call GET "/api/requisitions/$($otherReq.requisitionId)/profiles" $rec
    Check "Recruiter cannot list another recruiter's profiles (403/404)" ($r.Status -in 403, 404) "got $($r.Status)"
}
$r = Call GET '/api/reports' $rec
Check 'Recruiter report is limited to own data (or refused)' ($r.Status -eq 403 -or ($r.Status -eq 200 -and @($r.Data.byRecruiter).Count -eq 0)) "got $($r.Status)" 
Check 'Recruiter cannot set KPI targets (403)' ((Call PUT '/api/kpis/targets' $rec @{ targets = @() }).Status -eq 403)
$candAll = (Call GET '/api/candidates' $rec).Data
Check 'Recruiter candidate list holds only own candidates' (@($candAll | Where-Object { $_.recruiterUserId -ne $rec }).Count -eq 0)

# ---------------------------------------------------------------- 2. requisition and JD
Section 'Requisition and job description'
# A client hire, so Client Submitted and the client rounds can be tested (they are only for client hires, agreed 23 Dec).
$jd = @{ title = "E2E Test $tag"; location = 'Hyderabad'; openings = 2; recruiterUserId = $rec; hireType = 'Client'; clientName = 'Example Client'
         experienceRequired = '3-6 years'; qualification = 'B.Tech'; budgetRange = '10-14 LPA'; noticePeriod = '30 days'
         keySkills = 'C#, .NET, SQL'; responsibilities = 'Build and maintain services.' }
$r = Call POST '/api/job-descriptions' $rec (Merge $jd @{ title = '' })
Check 'Create requisition without a title -> 400 with a title message' ($r.Status -eq 400 -and $r.Text -match 'title') (ErrText $r)
$r = Call POST '/api/job-descriptions' $rec (Merge $jd @{ hireType = 'Client'; clientName = '' })
Check 'Client hire without client name -> 400' ($r.Status -eq 400 -and $r.Text -match 'clientName') (ErrText $r)
$r = Call POST '/api/job-descriptions' $rec (Merge $jd @{ keySkills = ''; responsibilities = '' })
Check 'JD without key skills and responsibilities -> 400' ($r.Status -eq 400) (ErrText $r)
$r = Call POST '/api/job-descriptions' $rec (Merge $jd @{ openings = 0 })
Check 'Openings 0 -> 400' ($r.Status -eq 400) (ErrText $r)
$r = Call POST '/api/job-descriptions' $rec (Merge $jd @{ recruiterUserId = $otherRec })
Check 'Recruiter cannot create a requisition for another recruiter' ($r.Status -in 400, 403) "got $($r.Status)"
$r = Call POST '/api/job-descriptions' $rec $jd
Check 'Recruiter creates requisition + JD -> 201' ($r.Status -in 200, 201) (ErrText $r)
$reqId = [int]$r.Data.requisitionId
$row = (Sql 'SELECT r.Status, r.Openings, r.RecruiterUserId, (SELECT COUNT(*) FROM dbo.JobDescriptions j WHERE j.RequisitionId = r.RequisitionId) AS Jd FROM dbo.Requisitions r WHERE r.RequisitionId = @id' @{ id = $reqId }).Rows[0]
Check 'DB: requisition saved as Open, 2 openings, owned by the recruiter, with a JD' ($row.Status -eq 'Open' -and $row.Openings -eq 2 -and $row.RecruiterUserId -eq $rec -and $row.Jd -eq 1) "$($row.Status) $($row.Openings) $($row.RecruiterUserId) jd=$($row.Jd)"
$r = Call PUT "/api/requisitions/$reqId" $rec @{ title = "E2E Test $tag"; location = 'Bengaluru'; openings = 3 }
Check 'Edit requisition (location, openings) -> 200' ($r.Status -eq 200) (ErrText $r)
Check 'DB: requisition edit saved' ((SqlValue 'SELECT Location FROM dbo.Requisitions WHERE RequisitionId = @id' @{ id = $reqId }) -eq 'Bengaluru')
$r = Call PATCH "/api/requisitions/$reqId/status" $rec @{ status = 'On hold' }
Check 'Put requisition on hold -> 200' ($r.Status -eq 200) (ErrText $r)
Check 'DB: requisition status On hold saved' ((SqlValue 'SELECT Status FROM dbo.Requisitions WHERE RequisitionId = @id' @{ id = $reqId }) -eq 'On hold')
$r = Call PATCH "/api/requisitions/$reqId/status" $rec @{ status = 'Open' }
Check 'Reopen requisition -> 200' ($r.Status -eq 200) (ErrText $r)
$r = Call PATCH "/api/requisitions/$reqId/recruiter" $rec @{ recruiterUserId = $otherRec }
Check 'Recruiter cannot reassign a requisition (403)' ($r.Status -eq 403) "got $($r.Status)"
$r = Call GET "/api/requisitions/$reqId/timeline" $rec
Check 'Requisition timeline lists the changes' ($r.Status -eq 200 -and @($r.Data).Count -ge 2) (ErrText $r)

# ---------------------------------------------------------------- 3. candidates
Section 'Candidates (profiles)'
$p1 = NewProfile $reqId '01' $rec
Check 'Add candidate with all fields -> 201' ($p1.Status -in 200, 201) (ErrText $p1)
$app1 = [int]$p1.Data.applicationId; $cand1 = [int]$p1.Data.candidateId
$row = (Sql 'SELECT a.CallStatusId, a.ScreeningStatusId, a.StageId, c.PrimarySkills, c.YearOfPassing FROM dbo.CandidateApplications a JOIN dbo.Candidates c ON c.CandidateId = a.CandidateId WHERE a.ApplicationId = @id' @{ id = $app1 }).Rows[0]
Check 'DB: new application is Not called + Pending, no stage; new fields saved' ($row.CallStatusId -eq 1 -and $row.ScreeningStatusId -eq 1 -and $row.StageId -is [DBNull] -and $row.PrimarySkills -eq 'C#, .NET' -and $row.YearOfPassing -eq 2018) "$($row.CallStatusId)/$($row.ScreeningStatusId)/$($row.StageId)"
$dup = NewProfile $reqId '01' $rec
Check 'Same mobile and email again -> 400 (duplicate blocked)' ($dup.Status -eq 400 -and $dup.Text -match 'mobile|email') (ErrText $dup)
$base = @{ fullName = "Etoe Test $(Letters $tag) X"; mobile = '9876501234'; email = "e2e.$tag.x@example.com"; experienceYrs = 2; ctcLpa = 5; sourceId = $sources[0] }
$cases = @(
    @{ n = 'Empty name'; o = @{ fullName = '' }; f = 'fullName' },
    @{ n = 'Mobile with 9 digits'; o = @{ mobile = '987650123' }; f = 'mobile' },
    @{ n = 'Mobile starting with 5'; o = @{ mobile = '5876501234' }; f = 'mobile' },
    @{ n = 'Invalid email'; o = @{ email = 'not-an-email' }; f = 'email' },
    @{ n = 'Negative experience'; o = @{ experienceYrs = -1 }; f = 'experienceYrs' },
    @{ n = 'CTC missing with experience'; o = @{ ctcLpa = $null }; f = 'ctcLpa' },
    @{ n = 'Relevant experience above total'; o = @{ relevantExperienceYrs = 5 }; f = 'relevantExperienceYrs' },
    @{ n = 'Alternate number same as mobile'; o = @{ alternateMobile = '9876501234' }; f = 'alternateMobile' },
    @{ n = 'Year of passing 1900'; o = @{ yearOfPassing = 1900 }; f = 'yearOfPassing' },
    @{ n = 'Name over the length limit'; o = @{ fullName = ('A' * 400) }; f = 'fullName' },
    @{ n = 'Unknown source'; o = @{ sourceId = 250 }; f = 'sourceId' }
)
foreach ($c in $cases) {
    $b = Merge $base $c.o
    $r = Call POST "/api/requisitions/$reqId/profiles" $rec $b
    Check "Validation: $($c.n) -> 400 on $($c.f)" ($r.Status -eq 400 -and $r.Text -match $c.f) (ErrText $r)
}
Check 'DB: no rows saved by the failed validations' ((SqlValue "SELECT COUNT(*) FROM dbo.Candidates WHERE Email = @e" @{ e = "e2e.$tag.x@example.com" }) -eq 0)
$edit = @{ fullName = "Etoe Test $(Letters $tag) AB"; mobile = $p1.Data.mobile; email = $p1.Data.email; experienceYrs = 4; ctcLpa = 9; expectedCtcLpa = 12; sourceId = $sources[0]; currentCompany = 'Example Labs 2' }
$r = Call PUT "/api/requisitions/$reqId/profiles/$cand1" $rec $edit
Check 'Edit candidate -> 200' ($r.Status -eq 200) (ErrText $r)
Check 'DB: candidate edit saved' ((SqlValue 'SELECT CurrentCompany FROM dbo.Candidates WHERE CandidateId = @id' @{ id = $cand1 }) -eq 'Example Labs 2')
$r = Call GET "/api/requisitions/999999/profiles" $rec
Check 'Profiles of a missing requisition -> 404' ($r.Status -eq 404) "got $($r.Status)"

$p2 = NewProfile $reqId '02' $rec; $app2 = [int]$p2.Data.applicationId
$p3 = NewProfile $reqId '03' $rec; $app3 = [int]$p3.Data.applicationId
$p4 = NewProfile $reqId '04' $rec; $app4 = [int]$p4.Data.applicationId
Check 'Three more test candidates added' ($app2 -gt 0 -and $app3 -gt 0 -and $app4 -gt 0) "$app2 $app3 $app4"

# ---------------------------------------------------------------- 4. screening and calling
Section 'Screening and calling'
$r = Screen $app1 1 2 'Trying to shortlist without a call' $rec
Check 'Shortlist without a Connected/Interested call -> refused' ($r.Status -eq 400) "got $($r.Status) $(ErrText $r)"
$r = Screen $app1 4 1 'Asked to call later' $rec
Check 'Call back without a call-back time -> refused' ($r.Status -eq 400) "got $($r.Status) $(ErrText $r)"
$r = Screen $app1 3 1 'No answer, will try again' $rec
Check 'Record Not reachable with a remark -> 200' ($r.Status -eq 200) (ErrText $r)
Check 'DB: call status Not reachable, still Pending' ((SqlValue 'SELECT CAST(CallStatusId AS int) * 10 + ScreeningStatusId FROM dbo.CandidateApplications WHERE ApplicationId = @id' @{ id = $app1 }) -eq 31)
$r = Screen $app1 4 1 'Asked to call after 4 pm' $rec ((Get-Date).Date.AddDays(1).AddHours(16))
Check 'Record Call back with a time -> 200' ($r.Status -eq 200) (ErrText $r)
Check 'DB: call-back time saved' (-not ((SqlValue 'SELECT CallbackAt FROM dbo.CandidateApplications WHERE ApplicationId = @id' @{ id = $app1 }) -is [DBNull]))
$before = SqlValue 'SELECT COUNT(*) FROM dbo.ApplicationRemarks WHERE ApplicationId = @id' @{ id = $app1 }
$r = Screen $app1 3 1 '' $rec
$after = SqlValue 'SELECT COUNT(*) FROM dbo.ApplicationRemarks WHERE ApplicationId = @id' @{ id = $app1 }
Check 'Saving a call without a remark keeps the earlier remarks (call history)' ($r.Status -eq 200 -and $after -ge $before) "remarks before=$before after=$after"
foreach ($a in @($app1, $app3, $app4)) { $null = Screen $a 5 2 'Interested and fits the JD' $rec }
$before = SqlValue 'SELECT COUNT(*) FROM dbo.ApplicationRemarks WHERE ApplicationId = @id' @{ id = $app3 }
$null = Screen $app3 5 2 'Interested and fits the JD' $rec
Check 'Saving the same remark again does not store it twice' ((SqlValue 'SELECT COUNT(*) FROM dbo.ApplicationRemarks WHERE ApplicationId = @id' @{ id = $app3 }) -eq $before)
Check 'DB: shortlisted candidates are at stage Shortlisted' ((SqlValue 'SELECT COUNT(*) FROM dbo.CandidateApplications WHERE ApplicationId IN (@a, @b, @c) AND ScreeningStatusId = 2 AND StageId = 1' @{ a = $app1; b = $app3; c = $app4 }) -eq 3)
Check 'DB: call history and remarks recorded for candidate 01' ((SqlValue "SELECT COUNT(*) FROM dbo.ApplicationRemarks WHERE ApplicationId = @id" @{ id = $app1 }) -ge 3) 'ApplicationRemarks rows'
$r = Screen $app2 2 3 'Rejected: expects 20 LPA against a 14 LPA budget' $rec
Check 'Reject at screening -> 200' ($r.Status -eq 200) (ErrText $r)
Check 'DB: rejected at screening = stage Rejected' ((SqlValue 'SELECT StageId FROM dbo.CandidateApplications WHERE ApplicationId = @id' @{ id = $app2 }) -eq 10)
$r = Screen $app1 5 2 'Saved again with the same decision' $otherRec
Check "Another recruiter cannot update this candidate's screening" ($r.Status -in 400, 403, 404) "got $($r.Status)"

# ---------------------------------------------------------------- 5. pipeline moves
Section 'Interview pipeline moves'
$stageList = @((Call GET '/api/pipeline/stages' $rec).Data | ForEach-Object { [int]$_.stageId })
Check 'Schedule Interview is no longer offered (stage list without stage 2)' ($stageList.Count -gt 0 -and $stageList -notcontains 2) ($stageList -join ',')
$r = MoveStage @($app1) 2 $rec
Check 'Moving to the retired Schedule Interview stage -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = MoveStage @($app1) 4 $rec
Check 'Recruiter cannot skip stages (Shortlisted -> Round 1) -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = MoveStage @($app1) 4 $hr
Check 'HR Manager cannot skip stages either -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = MoveStage @($app3) 3 $rec
Check 'Shortlisted -> Interview Schedule by hand, no date needed -> 200' ($r.Status -eq 200) (ErrText $r)
Check 'DB: stage 3 is now named Interview Schedule (script 15)' ((SqlValue 'SELECT Name FROM dbo.PipelineStages WHERE StageId = 3') -eq 'Interview Schedule')
$r = MoveStage @($app3) 4 $rec
Check 'Round 1 by hand before Round 1 is booked -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = MoveStage @($app3) 11 $rec 'Wipro'
Check 'Recruiter cannot switch Interview Schedule -> Client Submitted (pair)' ($r.Status -eq 400) "got $($r.Status)"
$r = MoveStage @($app3) 11 $hr
Check 'Client Submitted without a client name -> 400' ($r.Status -eq 400 -and (ErrText $r) -match 'client') (ErrText $r)
$r = MoveStage @($app3) 11 $hr '@@@'
Check "Client Submitted with client name '@@@' -> 400" ($r.Status -eq 400) "got $($r.Status)"
$r = MoveStage @($app3) 11 $hr 'Wipro'
Check 'HR Manager can switch the pair (client Wipro) -> 200' ($r.Status -eq 200) (ErrText $r)
Check 'DB: client name saved on the application' ((SqlValue 'SELECT SubmittedToClient FROM dbo.CandidateApplications WHERE ApplicationId = @id' @{ id = $app3 }) -eq 'Wipro')
$r = MoveStage @($app2) 2 $rec
Check 'Candidate rejected at screening is not in the pipeline (404/400)' ($r.Status -in 400, 404) "got $($r.Status)"
$r = MoveStage @($app1) 99 $rec
Check 'Unknown stage -> 400/404' ($r.Status -in 400, 404) "got $($r.Status)"

# ---------------------------------------------------------------- 6. interviews: schedule, rules, reschedule
Section 'Interview scheduling'
$sch = @((Call GET '/api/interviews/schedulable' $rec).Data | Where-Object { $_.applicationId -eq $app1 })
$schText = if ($sch.Count) { "next=$($sch[0].nextStageId) options=$(@($sch[0].nextStageIds) -join ',')" } else { 'not offered' }
Check 'Candidate 01 is offered for Round 1 (with Client Round 1 as the pair)' ($sch.Count -eq 1 -and $sch[0].nextStageId -eq 4 -and (@($sch[0].nextStageIds) -contains 12)) $schText
$slot = FutureSlot 21 10 ([int]$tag.Substring(8, 2) % 50)
$r = Book $app1 4 (Get-Date).AddDays(-1) $panel[0..1] $rec
Check 'Book in the past -> 400' ($r.Status -eq 400) "got $($r.Status)"
$sunday = (Get-Date).Date.AddDays(14); while ($sunday.DayOfWeek -ne 'Sunday') { $sunday = $sunday.AddDays(1) }
$r = Book $app1 4 $sunday.AddHours(11) $panel[0..1] $rec
Check 'Book on a Sunday -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = Book $app1 4 $slot.Date.AddHours(8) $panel[0..1] $rec
Check 'Book at 08:00 (before 09:00) -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = Book $app1 4 $slot @() $rec
Check 'Book with no panel member -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = Book $app1 4 $slot $panel[0..1] $rec @{ durationMin = 10 }
Check 'Duration 10 minutes -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = Book $app1 4 $slot @(999999) $rec
Check 'Unknown interviewer -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = Book $app1 5 $slot $panel[0..1] $rec
Check 'Round 2 before Round 1 -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = Book $app1 4 $slot $panel[0..1] $rec
Check 'Book Round 1 (Technical, 2 panel members) -> 201' ($r.Status -in 200, 201) (ErrText $r)
$iv1 = [int]$r.Data.interviewId
$row = (Sql 'SELECT i.Status, i.StageId, (SELECT COUNT(*) FROM dbo.InterviewPanelMembers p WHERE p.InterviewId = i.InterviewId) AS Panel FROM dbo.Interviews i WHERE i.InterviewId = @id' @{ id = $iv1 }).Rows[0]
Check 'DB: interview saved as Scheduled, Round 1, 2 panel members' ($row.Status -eq 'Scheduled' -and $row.StageId -eq 4 -and $row.Panel -eq 2) "$($row.Status) $($row.StageId) $($row.Panel)"
Check 'DB: booking Round 1 moved the candidate to stage Round 1' ((SqlValue 'SELECT StageId FROM dbo.CandidateApplications WHERE ApplicationId = @id' @{ id = $app1 }) -eq 4)
$r = MoveStage @($app1) 1 $rec
Check 'Recruiter cannot move back (400)' ($r.Status -eq 400) "got $($r.Status)"
$r = MoveStage @($app1) 1 $hr
Check 'HR Manager can move back -> 200' ($r.Status -eq 200) (ErrText $r)
Check 'DB: moving back cancelled the booked Round 1 (reason "Stage changed by HR Manager")' ((SqlValue "SELECT Status + '|' + ISNULL(CancelReason, '') FROM dbo.Interviews WHERE InterviewId = @id" @{ id = $iv1 }) -eq 'Cancelled|Stage changed by HR Manager')
$null = MoveStage @($app1) 3 $rec
$r = Book $app1 4 $slot $panel[0..1] $rec
Check 'Round 1 booked again after the move back -> 201' ($r.Status -in 200, 201) (ErrText $r)
$iv1 = [int]$r.Data.interviewId
Check 'DB: candidate 01 back at Round 1' ((SqlValue 'SELECT StageId FROM dbo.CandidateApplications WHERE ApplicationId = @id' @{ id = $app1 }) -eq 4)
$r = Book $app1 12 (WorkDay $slot.AddDays(1)) $panel[0..1] $rec
Check 'Client Round 1 when Round 1 is booked -> 400 (one round per step)' ($r.Status -eq 400) "got $($r.Status)"
$sch4 = @((Call GET '/api/interviews/schedulable' $rec).Data | Where-Object { $_.applicationId -eq $app4 })
Check 'Shortlisted candidate is offered for Round 1 straight away' ($sch4.Count -eq 1)
$r = Book $app4 4 $slot $panel[0..1] $rec
Check 'Panel clash at the same time -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = Call POST "/api/interviews/$iv1/reschedule" $rec @{ scheduledAt = (IsoLocal (WorkDay $slot.AddDays(1))); durationMin = 45; reason = 'Candidate requested' }
Check 'Reschedule with a reason -> 200' ($r.Status -eq 200) (ErrText $r)
Check 'DB: reschedule count 1' ((SqlValue 'SELECT RescheduleCount FROM dbo.Interviews WHERE InterviewId = @id' @{ id = $iv1 }) -eq 1)
$r = Call POST "/api/interviews/$iv1/reschedule" $rec @{ scheduledAt = (IsoLocal (WorkDay $slot.AddDays(2))); durationMin = 45; reason = '' }
Check 'Reschedule without a reason -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = Scorecard $iv1 $panel[0] 'Recommend' $rec
Check 'Scorecard before the interview ends -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = Call POST "/api/interviews/$iv1/cancel" $rec @{ reason = 'Candidate did not join'; noShow = $true }
Check 'No-show before the start time -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = Call POST "/api/interviews/$iv1/held" $rec @{}
Check 'Record as held before the start time -> 400' ($r.Status -eq 400) "got $($r.Status)"

# ---------------------------------------------------------------- 7. feedback and round results
Section 'Feedback (scorecards)'
MoveIntoPast $iv1 2
$r = Scorecard $iv1 $panel[0] 'Recommend' $rec
Check 'Scorecard before the interview is recorded as held -> 400 (no assuming it took place)' ($r.Status -eq 400 -and (ErrText $r) -match 'held') (ErrText $r)
$r = Call POST "/api/interviews/$iv1/held" $rec @{}
Check 'Record the interview as held -> 200' ($r.Status -eq 200) (ErrText $r)
Check 'DB: interview status Held' ((SqlValue 'SELECT Status FROM dbo.Interviews WHERE InterviewId = @id' @{ id = $iv1 }) -eq 'Held')
$r = Call POST "/api/interviews/$iv1/held" $rec @{}
Check 'Record as held a second time -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = Scorecard $iv1 $panel[0] 'Recommend' $rec @{ overallRating = 6 }
Check 'Overall rating 6 -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = Scorecard $iv1 $panel[0] 'Recommend' $rec @{ comments = 'Too short' }
Check 'Comments under 15 characters -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = Scorecard $iv1 $panel[0] 'Recommend' $rec @{ strengths = '' }
Check 'Strengths missing -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = Scorecard $iv1 $panel[0] 'Maybe' $rec
Check 'Unknown recommendation -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = Scorecard $iv1 $panel[0] 'Selected' $rec
Check 'Old recommendation "Selected" -> 400 (HR''s form: Strongly Recommend / Recommend / Not Recommend)' ($r.Status -eq 400) "got $($r.Status)"
$crit = @((Call GET ("/api/interviews/criteria?roundType=Technical&applicationId=$app1") $rec).Data | ForEach-Object { $_.name })
Check 'Technical round: HR''s 6 criteria (needs script 20) plus JD key skills' ((@('Subject Knowledge', 'Communication Skills', 'Presentation', 'Behavioral Skills', 'Attitude', 'Body Language') | Where-Object { $crit -notcontains $_ }).Count -eq 0 -and $crit.Count -gt 6) ($crit -join ', ')
$critHr = @((Call GET ("/api/interviews/criteria?roundType=HR&applicationId=$app1") $rec).Data | ForEach-Object { $_.name })
Check 'HR round: exactly HR''s 6 criteria' ($critHr.Count -eq 6) ($critHr -join ', ')
$r = Scorecard $iv1 999999 'Recommend' $rec
Check 'Scorecard for someone not on the panel -> 400/404' ($r.Status -in 400, 404) "got $($r.Status)"
$r = Scorecard $iv1 $panel[0] 'Recommend' $rec
Check 'First panel scorecard -> 200' ($r.Status -eq 200) (ErrText $r)
Check 'DB: interview not completed until every scorecard is in' ((SqlValue 'SELECT Status FROM dbo.Interviews WHERE InterviewId = @id' @{ id = $iv1 }) -eq 'Held')
$r = Call POST "/api/interviews/$iv1/reschedule" $rec @{ scheduledAt = (IsoLocal (WorkDay $slot.AddDays(3))); durationMin = 45; reason = 'Candidate requested' }
Check 'Reschedule after a scorecard -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = Call POST "/api/interviews/$iv1/cancel" $rec @{ reason = 'Candidate unavailable'; noShow = $false }
Check 'Cancel after a scorecard -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = Scorecard $iv1 $panel[1] 'Recommend' $rec
Check 'Second panel scorecard -> 200' ($r.Status -eq 200) (ErrText $r)
$row = (Sql 'SELECT Status, Outcome FROM dbo.Interviews WHERE InterviewId = @id' @{ id = $iv1 }).Rows[0]
Check 'DB: interview Completed with result Recommend' ($row.Status -eq 'Completed' -and $row.Outcome -eq 'Recommend') "$($row.Status) $($row.Outcome)"
Check 'DB: candidate stays at Round 1 when the round completes (until Round 2 is booked)' ((SqlValue 'SELECT StageId FROM dbo.CandidateApplications WHERE ApplicationId = @id' @{ id = $app1 }) -eq 4)
Check 'DB: one scorecard per panel member' ((SqlValue 'SELECT COUNT(*) FROM dbo.InterviewScorecards WHERE InterviewId = @id' @{ id = $iv1 }) -eq 2)

# ---------------------------------------------------------------- 8. cancel, pair rounds, panel rejection
Section 'Cancel, client rounds and panel rejection'
$r = Book $app1 5 (WorkDay $slot.AddDays(4)) $panel[0..1] $rec
Check 'Round 2 after Round 1 is completed -> 201' ($r.Status -in 200, 201) (ErrText $r)
$iv2 = [int]$r.Data.interviewId
Check 'DB: booking Round 2 moved the candidate to stage Round 2' ((SqlValue 'SELECT StageId FROM dbo.CandidateApplications WHERE ApplicationId = @id' @{ id = $app1 }) -eq 5)
$r = Call POST "/api/interviews/$iv2/cancel" $rec @{ reason = 'Interviewer unavailable'; noShow = $false }
Check 'Cancel Round 2 with a reason -> 200' ($r.Status -eq 200) (ErrText $r)
Check 'DB: Round 2 Cancelled' ((SqlValue 'SELECT Status FROM dbo.Interviews WHERE InterviewId = @id' @{ id = $iv2 }) -eq 'Cancelled')
$r = Book $app1 13 (WorkDay $slot.AddDays(5)) $panel[0..1] $rec
Check 'After cancelling Round 2, Client Round 2 can be booked instead -> 201' ($r.Status -in 200, 201) (ErrText $r)
$iv3 = [int]$r.Data.interviewId
Check 'DB: candidate switched to stage Client Round 2 with that booking' ((SqlValue 'SELECT StageId FROM dbo.CandidateApplications WHERE ApplicationId = @id' @{ id = $app1 }) -eq 13)
Check 'DB: Client Round 2 saved with round type Client' ((SqlValue 'SELECT RoundType FROM dbo.Interviews WHERE InterviewId = @id' @{ id = $iv3 }) -eq 'Client')
MoveIntoPast $iv3 1
$null = Call POST "/api/interviews/$iv3/held" $rec @{}
$null = Scorecard $iv3 $panel[0] 'Not Recommend' $rec
$r = Scorecard $iv3 $panel[1] 'Recommend' $rec
Check 'Both Client Round 2 scorecards saved' ($r.Status -eq 200) (ErrText $r)
Check 'DB: tie Not Recommend / Recommend -> result Not Recommend (more careful wins)' ((SqlValue 'SELECT Outcome FROM dbo.Interviews WHERE InterviewId = @id' @{ id = $iv3 }) -eq 'Not Recommend')
$sch = @((Call GET '/api/interviews/schedulable' $hr).Data | Where-Object { $_.applicationId -eq $app1 })
Check 'Panel-rejected candidate is no longer offered for scheduling' ($sch.Count -eq 0)
$r = Book $app1 6 (WorkDay $slot.AddDays(6)) $panel[0..1] $hr
Check 'HR Round after a panel rejection -> 400 (also for HR)' ($r.Status -eq 400) "got $($r.Status)"
$r = MoveStage @($app1) 7 $hr
Check 'Move a panel-rejected candidate to Selected -> 400 (also for HR)' ($r.Status -eq 400) "got $($r.Status)"
$r = MoveStage @($app1) 10 $rec
Check 'Move the panel-rejected candidate to Rejected -> 200' ($r.Status -eq 200) (ErrText $r)
Check 'DB: candidate 01 at stage Rejected' ((SqlValue 'SELECT StageId FROM dbo.CandidateApplications WHERE ApplicationId = @id' @{ id = $app1 }) -eq 10)

# ---------------------------------------------------------------- 9. happy path to joining
Section 'Selected, offer, joining, KEKA'
$r = Call POST "/api/applications/$app4/keka-pushed" $rec
Check 'KEKA entry before Offered/Joined -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = Book $app4 4 (WorkDay $slot.AddDays(7)) $panel[0..1] $rec
$iv4 = [int]$r.Data.interviewId
Check 'Candidate 04: Round 1 booked' ($r.Status -in 200, 201) (ErrText $r)
MoveIntoPast $iv4 3
$null = Call POST "/api/interviews/$iv4/held" $rec @{}
$null = Scorecard $iv4 $panel[0] 'Strongly Recommend' $rec
$null = Scorecard $iv4 $panel[1] 'Strongly Recommend' $rec
Check 'DB: Round 1 Completed with result Strongly Recommend' ((SqlValue 'SELECT Outcome FROM dbo.Interviews WHERE InterviewId = @id' @{ id = $iv4 }) -eq 'Strongly Recommend')
$r = MoveStage @($app4) 7 $rec
Check 'Round 1 selected, but Selected is refused until Round 2 and HR Round (every round is mandatory)' ($r.Status -eq 400) "got $($r.Status)"
$r = MoveStage @($app4) 4 $rec
Check 'Candidate 04 is at Round 1 (moved when Round 1 was booked) -> 200' ($r.Status -eq 200) (ErrText $r)
$r = MoveStage @($app4) 5 $rec
Check 'Round 2 by hand before Round 2 is booked -> 400' ($r.Status -eq 400 -and (ErrText $r) -match 'booked') (ErrText $r)
# Client submission after internal Round 1 (agreed 23 Dec): the client's round is Client Round 2, then the HR Round (client's manager).
$r = Call POST "/api/pipeline/$app4/submit-to-client" $rec @{ clientName = '' }
Check 'Submit to client without a client name -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = Call POST "/api/pipeline/$app4/submit-to-client" $rec @{ clientName = 'Wipro' }
Check 'Submit candidate 04 to the client after Round 1 -> 200' ($r.Status -eq 200) (ErrText $r)
Check 'DB: client and date saved; candidate still at Round 1' ((SqlValue "SELECT SubmittedToClient + '|' + CONVERT(char(10), SubmittedToClientOn, 23) + '|' + CAST(StageId AS varchar(3)) FROM dbo.CandidateApplications WHERE ApplicationId = @id" @{ id = $app4 }) -eq "Wipro|$(Get-Date -Format 'yyyy-MM-dd')|4")
$r = Call POST "/api/pipeline/$app4/submit-to-client" $rec @{ clientName = 'Infosys' }
Check 'Submit to client a second time -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = Book $app4 5 (WorkDay $slot.AddDays(8)) $panel[0..1] $rec
Check 'Internal Round 2 after the client submission -> 400 (book Client Round 2)' ($r.Status -eq 400 -and (ErrText $r) -match 'Client Round 2') (ErrText $r)
# Round 2 and HR Round: book, hold, give feedback, then move the stage.
foreach ($round in @(@{ s = 13; days = 8; back = 2 }, @{ s = 6; days = 9; back = 1 })) {
    $r = Book $app4 $round.s (WorkDay $slot.AddDays($round.days)) $panel[0..1] $rec
    $ivx = [int]$r.Data.interviewId
    Check "Candidate 04: stage $($round.s) round booked" ($r.Status -in 200, 201) (ErrText $r)
    MoveIntoPast $ivx $round.back
    $null = Call POST "/api/interviews/$ivx/held" $rec @{}
    $null = Scorecard $ivx $panel[0] 'Recommend' $rec
    $null = Scorecard $ivx $panel[1] 'Strongly Recommend' $rec
    Check "DB: candidate 04 moved to stage $($round.s) when that round was booked" ((SqlValue 'SELECT StageId FROM dbo.CandidateApplications WHERE ApplicationId = @id' @{ id = $app4 }) -eq $round.s)
}
foreach ($s in 7, 8, 9) {
    $r = MoveStage @($app4) $s $rec
    Check "Move candidate 04 to stage $s -> 200" ($r.Status -eq 200) (ErrText $r)
}
$r = Call POST "/api/applications/$app4/keka-pushed" $rec
Check 'Record KEKA entry for a joiner -> 200' ($r.Status -eq 200) (ErrText $r)
$r = MoveStage @($app4) 4 $hr
Check 'HR Manager cannot move a candidate back below completed rounds -> 400' ($r.Status -eq 400 -and (ErrText $r) -match 'completed') (ErrText $r)
Check 'DB: KEKA entry date saved' (-not ((SqlValue 'SELECT KekaPushedOn FROM dbo.CandidateApplications WHERE ApplicationId = @id' @{ id = $app4 }) -is [DBNull]))
$r = Call PUT "/api/requisitions/$reqId" $rec @{ title = "E2E Test $tag"; location = 'Bengaluru'; openings = 0 }
Check 'Openings below the number joined -> 400' ($r.Status -eq 400) "got $($r.Status)"
# Rejecting a candidate cancels their open interviews (agreed 23 Dec). Candidate 03 is at Client Submitted (client Wipro).
$r = Book $app3 12 (WorkDay $slot.AddDays(13)) $panel[0..1] $rec
$ivRej = [int]$r.Data.interviewId
Check 'Candidate 03: Client Round 1 booked (client-hire requisition)' ($r.Status -in 200, 201) (ErrText $r)
Check 'DB: candidate 03 moved to Client Round 1 when it was booked' ((SqlValue 'SELECT StageId FROM dbo.CandidateApplications WHERE ApplicationId = @id' @{ id = $app3 }) -eq 12)
$r = MoveStage @($app3) 11 $hr 'Wipro'
Check 'HR Manager moves candidate 03 back to Client Submitted -> 200' ($r.Status -eq 200) (ErrText $r)
Check 'DB: the open Client Round 1 was cancelled; client still Wipro' ((SqlValue "SELECT i.Status + '|' + a.SubmittedToClient FROM dbo.Interviews i JOIN dbo.CandidateApplications a ON a.ApplicationId = i.ApplicationId WHERE i.InterviewId = @id" @{ id = $ivRej }) -eq 'Cancelled|Wipro')
$r = Book $app3 12 (WorkDay $slot.AddDays(14)) $panel[0..1] $rec
$ivRej = [int]$r.Data.interviewId
Check 'Client Round 1 booked again -> 201' ($r.Status -in 200, 201) (ErrText $r)
$r = MoveStage @($app3) 10 $rec
Check 'Reject candidate 03 while Client Round 1 is booked -> 200' ($r.Status -eq 200) (ErrText $r)
Check 'DB: the booked Client Round 1 was cancelled with reason "Candidate rejected"' ((SqlValue "SELECT Status + '|' + ISNULL(CancelReason, '') FROM dbo.Interviews WHERE InterviewId = @id" @{ id = $ivRej }) -eq 'Cancelled|Candidate rejected')
Check 'DB: the cancellation is in the interview history' ((SqlValue "SELECT COUNT(*) FROM dbo.InterviewEvents WHERE InterviewId = @id AND EventType = 'Cancelled'" @{ id = $ivRej }) -eq 1)

# ---------------------------------------------------------------- 10. dashboard, reports, KPIs vs database
Section 'Dashboard, reports and KPIs'
$dash = (Call GET '/api/dashboard' $hr).Data
$sqlOpen = SqlValue "SELECT SUM(CASE WHEN r.Openings - ISNULL(j.n, 0) > 0 THEN r.Openings - ISNULL(j.n, 0) ELSE 0 END) FROM dbo.Requisitions r LEFT JOIN (SELECT RequisitionId, COUNT(*) AS n FROM dbo.CandidateApplications WHERE StageId = 9 AND IsActive = 1 GROUP BY RequisitionId) j ON j.RequisitionId = r.RequisitionId WHERE r.Status <> 'Closed' AND r.IsDeleted = 0"
Check 'Dashboard Open positions matches the database' ([int]$dash.openPositions -eq [int]$sqlOpen) "api=$($dash.openPositions) sql=$sqlOpen"
$sqlOffers = SqlValue 'SELECT COUNT(*) FROM dbo.CandidateApplications a JOIN dbo.Requisitions r ON r.RequisitionId = a.RequisitionId WHERE a.StageId = 8 AND a.IsActive = 1 AND r.IsDeleted = 0'
Check 'Dashboard Offers out matches the database' ([int]$dash.offersOut -eq [int]$sqlOffers) "api=$($dash.offersOut) sql=$sqlOffers"
$r = Call GET '/api/reports' $hr
Check 'Report (last 30 days) -> 200 with 8 funnel steps' ($r.Status -eq 200 -and @($r.Data.funnel).Count -eq 8) (ErrText $r)
$from = (Get-Date).AddDays(-400).ToString('yyyy-MM-dd'); $to = (Get-Date).ToString('yyyy-MM-dd')
$r = Call GET "/api/reports?from=$from&to=$to" $hr
Check 'Report period over one year -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = Call GET "/api/reports?from=$to&to=$from" $hr
Check 'Report start after end -> 400' ($r.Status -eq 400) "got $($r.Status)"
$k = Call GET '/api/kpis' $rec
Check 'Recruiter KPIs -> 200, only own row' ($k.Status -eq 200 -and @($k.Data | Where-Object { $_.recruiterUserId -ne $rec }).Count -eq 0) (ErrText $k)
$nav = Call GET '/api/nav-counts' $rec
Check 'Menu counts -> 200' ($nav.Status -eq 200) (ErrText $nav)

# ---------------------------------------------------------------- 11. closed requisition
Section 'Closed requisition'
$r = Call PATCH "/api/requisitions/$reqId/status" $rec @{ status = 'Closed' }
Check 'Close the test requisition -> 200' ($r.Status -eq 200) (ErrText $r)
$r = Call PUT "/api/requisitions/$reqId" $rec @{ title = "E2E Test $tag"; location = 'Chennai'; openings = 3 }
Check 'Edit a closed requisition -> 400' ($r.Status -eq 400) "got $($r.Status)"
$r = NewProfile $reqId '05' $rec
Check 'Add a candidate to a closed requisition -> 400' ($r.Status -eq 400) "got $($r.Status)"

# ---------------------------------------------------------------- summary
$pass = @($results | Where-Object { $_.Result -eq 'PASS' }).Count
$fail = @($results | Where-Object { $_.Result -eq 'FAIL' }).Count
$outDir = Join-Path $here "output"   # test results go here; git ignores this folder
if (-not (Test-Path $outDir)) { New-Item -ItemType Directory -Path $outDir | Out-Null }
$csv = Join-Path $outDir "results-$tag.csv"
$results | Export-Csv -NoTypeInformation -Path $csv -Encoding UTF8
Write-Host ''
Write-Host "Run $tag finished: $pass passed, $fail failed. Results: $csv" -ForegroundColor Yellow
Write-Host "Test requisition id $reqId (closed). Test candidates are named 'Etoe Test $(Letters $tag) ..'." -ForegroundColor Yellow
