# Patient Registration Service

An ASP.NET Core Web API (.NET 9) that registers patients and retrieves patient records — the backend of the **Patient Registration System**, a full-stack healthcare intake application built by **Maneesh Chintalapudi**.

The companion React frontend lives in
[patient-registration-form-react](https://github.com/ManeeshChintalapudi12/patient-registration-form-react).
In the deployed setup the frontend runs on **Azure Static Web Apps** and this API runs on **Azure App Service**, with patient data stored in **SQL Server** via Entity Framework Core.

![Patient Registration System architecture](docs/architecture.svg)

## Features

- **Register a patient** — `POST /api/Patient/Register` validates and persists a patient record.
- **Retrieve a patient** — `GET /api/Patient/GetPatientInformation/{patientId}` returns a saved record or `404`.
- **Server-side validation** — `[Required]` and `[StringLength]` attributes on the model, plus a custom `IValidatableObject` rule that rejects missing or future dates of birth. Invalid registrations return `400` before anything reaches the database.
- **Swagger / OpenAPI** — interactive API documentation in the Development environment (Swashbuckle).
- **CORS policy** for the React frontend origins (`http://localhost:3000` and the Azure Static Web App).
- **EF Core migrations** for the SQL Server schema.
- **Integration tests** — xUnit tests that host the real API in-memory with `WebApplicationFactory` and swap SQL Server for EF Core's in-memory provider (6 tests, all passing).

## Architecture

```mermaid
flowchart LR
    User[Patient / front-desk staff] --> UI[React registration form]
    UI -->|POST /api/Patient/Register| API[ASP.NET Core Web API]
    API -->|Add / FindAsync| EF[EF Core 9 - ApplicationDbContext]
    EF -->|SaveChangesAsync| DB[(SQL Server - Patients)]
    API -->|200 OK / patient record| UI
    API -.->|invalid input| BadReq[400 Bad Request]
```

### Components

| Component | Location | Responsibility |
| --- | --- | --- |
| API host | `Program.cs` | Configures controllers, Swagger, the CORS policy, and the EF Core `DbContext` (SQL Server). |
| Controller | `Controllers/PatientControllers.cs` | `PatientController` — registration and retrieval endpoints. |
| Model | `Models/Patient.cs` | Patient entity with data-annotation and custom validation rules. |
| Data layer | `Data/ApplicationDbContext.cs` | EF Core context exposing the `Patients` set. |
| Migrations | `Migrations/` | EF Core migrations and the model snapshot for SQL Server. |
| Tests | `PatientRegistrationService.Tests/` | End-to-end API tests using `WebApplicationFactory<Program>` and an in-memory database. |

### Data flow

1. The React form collects patient details (name, date of birth, insurance, phone, address, gender, marital status, medical history) and posts them as JSON.
2. `[ApiController]` model validation runs first — required-field, length, and date-of-birth rules. Failures return `400` with per-field messages.
3. `PatientController.Register` adds the patient to the `ApplicationDbContext` and saves it to SQL Server.
4. The API returns `200` with the saved patient, including its generated `Id`.
5. A later `GET` by id loads the same record with `FindAsync`, or returns `404` when the id is unknown.

## API

| Method | Route | Success | Errors |
| --- | --- | --- | --- |
| `POST` | `/api/Patient/Register` | `200` — `{ message, patient }` | `400` — missing body or validation failure |
| `GET` | `/api/Patient/GetPatientInformation/{patientId}` | `200` — patient JSON | `404` — patient not found |

Example request body:

```json
{
  "firstName": "Jane",
  "lastName": "Doe",
  "dateOfBirth": "1990-05-15T00:00:00",
  "insurance": "Acme Health",
  "phone": 5551234567,
  "streetAddress": "123 Main St",
  "city": "Dallas",
  "state": "TX",
  "zipCode": "75001",
  "country": "USA",
  "selectGender": "Female",
  "medicalHistory": ["Asthma"],
  "maritalStatus": "Single"
}
```

## Tech stack

- .NET 9 / ASP.NET Core Web API
- Entity Framework Core 9 (SQL Server provider)
- Swashbuckle (Swagger / OpenAPI)
- xUnit + `Microsoft.AspNetCore.Mvc.Testing` for integration tests
- GitHub Actions → Azure App Service deployment

## Run locally

Prerequisites: .NET 9 SDK and a SQL Server instance (or LocalDB / a container).

```bash
# 1. Provide a connection string (user secrets keep it out of source control)
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=PatientRegistration;Trusted_Connection=True;TrustServerCertificate=True"

# 2. Create the schema
dotnet ef database update

# 3. Run (http profile: http://localhost:5073)
dotnet run
```

In Development, Swagger UI is available at `/swagger`. A ready-to-edit request file is in `PatientRegistrationService.http`.

> The `appsettings.json` in this repo points at the author's Azure SQL instance. Use your own connection string via user secrets or the `ConnectionStrings__DefaultConnection` environment variable, and never commit credentials.

## Tests

```bash
dotnet test
```

The suite hosts the API in-memory and replaces SQL Server with EF Core's in-memory provider, so no database or connection string is needed. It covers: a valid registration returning `200` and persisting, missing first/last name returning `400`, missing and future dates of birth returning `400`, and an unknown patient id returning `404`. **6 tests, all passing.**

## Deployment

GitHub Actions workflows in `.github/workflows/` build and deploy the API to the Azure App Service `mc-patient-registration-service` on pushes to `main` (see `main_mc-patient-registration-service.yml`). The React frontend is deployed separately to Azure Static Web Apps from its own repository.

## Project structure

```text
Controllers/                       PatientController (register + retrieve)
Data/                              ApplicationDbContext (EF Core)
Models/                            Patient entity + validation rules
Migrations/                        EF Core migrations for SQL Server
PatientRegistrationService.Tests/  xUnit integration tests
docs/                              Architecture diagram (SVG + PNG)
Program.cs                         Host setup: controllers, Swagger, CORS, DbContext
```
