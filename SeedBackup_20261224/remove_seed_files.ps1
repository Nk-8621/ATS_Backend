# Backs up and then deletes ONLY the seed JD/resume files (seed-jd-req-*.pdf, seed-resume-*.pdf) from the upload folder.
# GUID-named files uploaded through the app and all PAN files are not touched.
# Run in PowerShell (as Administrator on the server). Works on the PC and the server.
$root   = "C:\ATS_Uploads"
$backup = "C:\ATS_Backup\SeedFiles_20261224"      # outside the upload folder
if (-not (Test-Path $root)) { Write-Host "No upload folder at $root - nothing to do." -ForegroundColor Yellow; return }
$files = @(Get-ChildItem "$root\JD\seed-jd-req-*.pdf" -ErrorAction SilentlyContinue) +
         @(Get-ChildItem "$root\Resume\seed-resume-*.pdf" -ErrorAction SilentlyContinue)
Write-Host "Seed files found: $($files.Count) (expected 51 on the PC, probably 0 on the server)"
if ($files.Count -eq 0) { return }
New-Item -ItemType Directory -Force -Path "$backup\JD", "$backup\Resume" | Out-Null
foreach ($f in $files) { Copy-Item $f.FullName -Destination "$backup\$($f.Directory.Name)\" -Force }
$copied = (Get-ChildItem $backup -Recurse -File).Count
if ($copied -lt $files.Count) { Write-Host "Backup incomplete ($copied of $($files.Count)). Nothing deleted." -ForegroundColor Red; return }
$files | Remove-Item
Write-Host "Backed up to $backup and deleted $($files.Count) seed files." -ForegroundColor Green
Get-ChildItem $root -Recurse -File | Group-Object { $_.Directory.Name } | Select-Object Name, Count
