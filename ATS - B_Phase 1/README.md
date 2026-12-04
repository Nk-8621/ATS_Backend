# ATS - B_Phase 1 (Backend)

.NET 8 Web API and SQL Server scripts for the Application Tracking System, Phase 1.
The frontend lives in the separate **ATS - F_Phase 1** folder.

## Structure

```
ATS - B_Phase 1/
├── Ats.sln                 ← open in Visual Studio
├── Api/                    HTTP layer: controllers, middleware, sign-in, Swagger, settings
├── Logic/                  Business rules, validation, DTOs (no HTTP, no SQL)
├── Repository/             Data access: SQL Server (ADO.NET) + in-memory dev store
└── Database/               SQL scripts (run in SSMS)
```

References run one way: **Api → Logic → Repository**. Api also references Repository only to register its classes in `Program.cs`.

| Project | Folder | Contents |
| --- | --- | --- |
| Ats.Api | `Api/` | `Controllers/` (RequisitionsController, UsersController), `Middleware/` (error handling, dev sign-in), `Auth/`, `Program.cs`, `appsettings*.json` |
| Ats.Logic | `Logic/` | `Requisitions/` (RequisitionService = rules, RequisitionModels = DTOs and requests), `Users/` (UserService), `Auth/` (CurrentUser), `Common/` (errors) |
| Ats.Repository | `Repository/` | `Requisitions/` (SqlRequisitionRepository), `Users/` (SqlUserRepository), `Data/` (connection, helpers), `InMemory/` (dev store) |

## Run

1. **Database:** create an empty database with any name (for example `ATS_Local_NK`) and **select it** in the SSMS database dropdown. Then run `01` → `02` → `03` for the full schema with sample data, or only `04`, which covers just the Requisitions page. The scripts run in whichever database is selected and refuse to run in `master`.
2. **Connection:** set `ConnectionStrings:Ats` in `Api/appsettings.Development.json`, using your database name in `Database=...`.
3. **Start:** open `Ats.sln`, set **Ats.Api** as the startup project, choose the **http** profile and press F5. Swagger opens at `http://localhost:5001/swagger`. The API runs on plain HTTP locally, so no certificate is needed, and the frontend calls this address by default.
   - No SQL Server yet? Choose the **inmemory** profile to run with built-in sample data.
   - From the command line: `dotnet run --project Api --launch-profile http`.

NuGet packages: Microsoft.Data.SqlClient (Repository), Microsoft.Extensions.Logging.Abstractions (Logic), Swashbuckle.AspNetCore (Api).

## Database scripts

| Script | Run where | Purpose |
| --- | --- | --- |
| `01_create_schema.sql` | Dev, test, prod | All 18 tables, sequence, indexes. **Drops ATS tables first; never re-run on production after go-live.** |
| `02_reference_data.sql` | Dev, test, prod | Lookup values (roles, statuses, stages, sources, portals) |
| `03_sample_data.sql` | Dev, test | Sample users, requisitions, JDs, candidates, interviews, history |
| `04_requisitions_module.sql` | Any | Requisitions page only. Creates only what is missing, so it is safe on its own or after 01–03. |

Sample users: `hrmanager` (HR Manager), `anil`, `priya`, `kiran` (Recruiters). The password hashes are placeholders; set real ones through the application.

## Requisition API

| Method | Path | Who | Notes |
| --- | --- | --- | --- |
| GET | `/api/requisitions[?recruiterUserId=]` | Both | Recruiters always get their own; the filter applies to the HR Manager only. Newest first. |
| GET | `/api/requisitions/{id}` | Both | Another recruiter's requisition returns 404 |
| POST | `/api/requisitions` | Both | `{ title, location, openings }`; the HR Manager also sends `recruiterUserId`. Returns 201 + the row. |
| PATCH | `/api/requisitions/{id}/status` | Both (own) | `{ "status": "Open" \| "On hold" \| "Closed" }` |
| PATCH | `/api/requisitions/{id}/recruiter` | HR Manager | `{ "recruiterUserId": n }` |
| GET | `/api/users/recruiters` | Both | Active recruiters |
| GET | `/api/auth/me` | Both | Signed-in user |
| GET | `/api/dev/users` | Development only | Users for the "Sign in as" picker |

- **On create**, the REQ code comes from the database sequence (REQ-106, REQ-107…). Status starts as Open, and CreatedBy, CreatedOn and an AuditLog row are written in one transaction.
- **Validation:** job title is required (max 150 characters), location is required (max 100), and openings must be a whole number from 1 to 999.
- **Errors** are returned as `{ "message", "errors": { "field": ["..."] } }`.

**Temporary sign-in:** until username/password login (T08) is built, the API reads the user from the `X-User-Id` header. This is allowed only when `DevAuth:Enabled` is true in Development; the API refuses to start with it on elsewhere.
