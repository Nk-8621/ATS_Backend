# ATS - B_Phase 1 (Backend)

.NET 8 Web API and SQL Server scripts for the Application Tracking System, Phase 1.
The structure follows the company's TechEff backend (Api → Logic → Repository, EF Core, AutoMapper, Serilog).
The frontend lives in the separate **ATS - F_Phase 1** folder.

## Structure

```
ATS - B_Phase 1/
├── Ats.sln                        ← open in Visual Studio
├── Ats.Api/                       HTTP layer
│   ├── Controllers/               RequisitionsController, UsersController
│   ├── Middleware/                DevHeaderAuthMiddleware (temporary sign-in)
│   ├── AttributeFilters/          [AuthorizeUser]
│   ├── Properties/                launchSettings.json (http profile, port 5001)
│   ├── MappingProfile.cs          AutoMapper: entity → DTO
│   ├── Program.cs
│   └── appsettings*.json
├── Ats.Api.Logic/                 Business rules
│   ├── Abstractions/              IRequisitionService, IUserService
│   ├── Services/                  RequisitionService, UserService
│   ├── Requests/                  Request bodies (CreateRequisitionRequest, ...)
│   ├── Responses/                 UserDetail (signed-in user), ErrorResponse
│   ├── DTO/                       RequisitionDto, UserSummaryDto
│   ├── Helpers/                   CurrentUserContextHelper, ValidationErrors
│   ├── Extensions/                AddAtsApiLogic(), LoggerExtensions (CreateHttpException)
│   ├── CustomExceptions/          DataNotFound (404), ValidationFailed (400), Forbidden (403), NotSignedIn (401)
│   └── Common/Constants/          RoleCodes, RequisitionStatus, limits
├── Ats.Api.Repository/            Data access (EF Core)
│   ├── ApplicationDbContext.cs
│   ├── Abstractions/              IApplicationDbContext
│   ├── Models/                    Role, User, Requisition, AuditLog (one class per table)
│   ├── Extensions/                AddAtsApiRepository()
│   └── Options/                   AtsApiDataOptions
└── Database/                      SQL scripts (run in SSMS)
```

References run one way: **Ats.Api → Ats.Api.Logic → Ats.Api.Repository**.

## How to add a new screen's API (same pattern as Requisitions)

1. **Repository:** add an entity class per table in `Models/` (with `[Table("...")]`), add its `DbSet` to `IApplicationDbContext` and `ApplicationDbContext`.
2. **Logic:** add request classes in `Requests/`, DTOs in `DTO/`, the interface in `Abstractions/` and the service in `Services/`. Register it in `Extensions/RegistrationExtensions.cs`. Throw the custom exceptions for business errors.
3. **Api:** add the entity → DTO maps to `MappingProfile.cs`, and a controller with `[AuthorizeUser]` and a `try/catch` that returns `_log.CreateHttpException(...)`.

The tables are created by the SQL scripts, not by EF migrations, so keep the entity classes matching the scripts.

## Run

1. **Database:** select your database (for example `ATS_Local_NK`) in SSMS and run `01` → `02` → `03`, or only `04` for the Requisitions page.
2. **Connection:** set `ConnectionStrings:Ats` in `Ats.Api/appsettings.Development.json`.
3. **Start:** open `Ats.sln`, set **Ats.Api** as the startup project, choose the **http** profile and press F5. Swagger opens at `http://localhost:5001/swagger`.

NuGet packages: EF Core SqlServer 8.0.5 (Repository), AutoMapper 13.0.1 (Logic, Api), Serilog.AspNetCore 8.0.1 and Swashbuckle.AspNetCore (Api).

## Database scripts

| Script | Run where | Purpose |
| --- | --- | --- |
| `01_create_schema.sql` | Dev, test, prod | All 18 tables, sequence, indexes. **Drops ATS tables first; never re-run on production after go-live.** |
| `02_reference_data.sql` | Dev, test, prod | Lookup values (roles, statuses, stages, sources, portals) |
| `03_sample_data.sql` | Dev, test | Sample users, requisitions, JDs, candidates, interviews, history |
| `04_requisitions_module.sql` | Any | Requisitions page only. Creates only what is missing. |
| `05_requisition_dates.sql` | Databases created before 7 Dec 2026 | Adds `StartDate` / `EndDate` to Requisitions and fills them for existing rows. Safe to run more than once. |

Sample users: `hrmanager` (HR Manager), `anil`, `priya`, `kiran` (Recruiters).

## Requisition API

| Method | Path | Who | Notes |
| --- | --- | --- | --- |
| GET | `/api/requisitions[?recruiterUserId=]` | Both | Recruiters always get their own; the filter applies to the HR Manager only. Newest first. |
| GET | `/api/requisitions/{id}` | Both | Another recruiter's requisition returns 404 |
| POST | `/api/requisitions` | Both | `{ title, location, openings }`; the HR Manager also sends `recruiterUserId`. Returns 201 + the row. The screen now creates requisitions through `POST /api/job-descriptions` instead. |
| PATCH | `/api/requisitions/{id}/status` | Both (own) | `{ "status": "Open" \| "On hold" \| "Closed" }` |
| PATCH | `/api/requisitions/{id}/recruiter` | HR Manager | `{ "recruiterUserId": n }` |
| GET | `/api/users/recruiters` | Both | Active recruiters |
| GET | `/api/auth/me` | Both | Signed-in user |
| GET | `/api/dev/users` | Development only | Users for the "Sign in as" picker |

- **Dates:** `startDate` is the day the requisition is created (India date); `endDate` is set when the status becomes Closed and cleared if it is reopened. The Requisitions page shows the duration for closed requisitions.
- **On create**, the REQ code comes from the database sequence (REQ-106, REQ-107…). Status starts as Open; the requisition and its AuditLog row are saved in one transaction.
- **Errors** are returned as `{ "code", "message", "details", "errors": { "field": ["..."] } }`. `details` (the underlying error) is filled for unexpected errors in Development only.

**Temporary sign-in:** until the real login (T08) is built, the API reads the user from the `X-User-Id` header. This is allowed only when `DevAuth:Enabled` is true in Development; the API refuses to start with it on elsewhere.

## Job Description API

| Method | Path | Who | Notes |
| --- | --- | --- | --- |
| GET | `/api/job-descriptions` | Both | Visible requisitions with `hasJd` and `jdFileName` |
| POST | `/api/job-descriptions` | Both | **Add new**: role name (`title`), location, openings, `recruiterUserId` (HR Manager) + the JD fields. Creates REQ-10x and its JD in one transaction. Returns 201 + the JD. |
| GET | `/api/requisitions/{id}/job-description` | Both | JD fields are null when no JD exists yet |
| PUT | `/api/requisitions/{id}/job-description` | Both (own) | Creates or updates. `hireType` Internal/Client (client name required for Client); key skills or responsibilities required. |
| POST | `/api/requisitions/{id}/job-description/file` | Both (own) | multipart, field `file`: PDF, DOC or DOCX up to 500 KB. Save the JD first. A new file replaces the old one. |

- Hire type and client name are stored on the requisition.
- Files are saved on the API server under `FileStorage:RootPath` (default `Ats.Api/App_Data/Uploads/JD/`) with a generated name; the `Documents` table keeps the original name, type and size. The file's first bytes are checked, so a renamed file of another type is rejected. A replaced file is marked deleted, not removed.

## Profiles API (Requisitions → Profiles)

| Method | Path | Who | Notes |
| --- | --- | --- | --- |
| GET | `/api/requisitions/{id}/profiles` | Both (own) | Candidates on the requisition, newest first, with resume and PAN file names |
| POST | `/api/requisitions/{id}/profiles` | Both (own) | Adds a candidate. Returns 201 + the profile. |
| PUT | `/api/requisitions/{id}/profiles/{candidateId}` | Both (own) | Edits the candidate's details |
| POST | `/api/requisitions/{id}/profiles/{candidateId}/resume` | Both (own) | multipart, field `file`: PDF, DOC or DOCX up to 500 KB. Replaces any earlier resume. |
| POST | `/api/requisitions/{id}/profiles/{candidateId}/pan` | Both (own) | multipart, field `file`: PDF, JPG or PNG up to 500 KB. Replaces any earlier copy. |
| GET | `/api/candidate-sources` | Both | Source dropdown (Manual upload, Naukri, LinkedIn, ...) |

- Required: name, mobile (10 digits starting 6-9; spaces, dashes and +91 are removed), email, experience (0-60 yrs). CTC is required when experience is more than 0.
- **Mobile and email are unique across all candidates**: a duplicate is blocked with a field error.
- A new profile starts as *Not called* / *Pending* screening, ready for the Screening & Calling screen.
- Resume parsing (auto-fill from the resume) is not included yet; the recruiter types the details.
- All uploads go through `Helpers/UploadedFileValidator` (type, 500 KB limit, real file signature).
