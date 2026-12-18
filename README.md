# Freshservice automation hub

Freshservice Automation Hub automates onboarding, access maintenance, IT asset reporting, and weekly change review for a tax agency service desk. It combines a .NET service layer, an interactive Blazor application, and a scheduled synchronization worker with configurable filing-season controls.

## Overview

- Routes new-hire requests into access, equipment, and account tasks.
- Previews authoritative roster changes and applies approved access updates with an audit trail.
- Presents SLA, ticket aging, first-response, change calendar, and asset warranty reports.
- Produces weekly CAB packs with freeze conflicts, risk, impact, rollback, and approval details.
- Supports bulk administration with PowerShell and deployment through IIS.

## Architecture

```mermaid
flowchart LR
    Freshservice <--> Client[Typed HTTP client]
    Client <--> Services[Application services]
    Webhook --> Services
    Worker[BackgroundService] --> Services
    UI[Blazor Interactive Server] --> Services
    API[ASP.NET Core API] --> Services
    Services <--> EF[EF Core]
    EF <--> SQL[(SQL Server or SQLite)]
```

The local Freshservice API serves synthetic v2 fixtures and accepts administration writes in memory. The same client and services connect to a configured Freshservice endpoint.

## Design decisions

- Service contracts keep the UI and synchronization worker independent of persistence.
- EF Core migrations define the data model and SQL Server reporting views and procedure.
- Webhook requests use a shared secret and persist event IDs to skip duplicate work.
- Roster preview and approval bind the operator's decision to the computed changes.
- Reports use UTC and carry their filters into downloadable files.

## Getting started

### Prerequisites

Install the .NET 10 SDK, Bash, Python 3, and PowerShell 7 for administration.

### Run

```sh
scripts/dev_up.sh
```

Open http://localhost:5080 and use the reporting and CAB screens. The fake API listens on port 5081. The hosted worker starts with the web application and performs the initial synchronization, followed by nightly updates.

```sh
scripts/measure.sh
scripts/dev_down.sh
```

For a configured Freshservice endpoint, set `Freshservice:BaseUrl`, `Freshservice:ApiKey`, and `Webhook:Secret` through environment variables or .NET user secrets. Configure `ConnectionStrings:SqlServer` for SQL Server. See the [IIS deployment runbook](docs/iis-deployment.md) for packaging and deployment.

### Test

```sh
dotnet build -c Release
dotnet test -c Release
```

GitHub Actions defines SQLite and SQL Server 2022 integration jobs. Set `TEST_SQLSERVER` to a server connection string to exercise SQL Server database objects.

## Results

See the [measurement report](docs/results.md) for recorded onboarding, reconciliation, and report timings. The [PowerShell administration article](docs/admin-script.md) records the bulk asset reassignment and agent deactivation checks.

## Roadmap

- Evaluate OAuth credentials and restricted-group approval state.
- Add scoped operator authorization and a durable distributed automation queue.
- Schedule report delivery and CAB review reminders.
- Evaluate native Freshservice offboarding orchestration.

## Repository structure

| Path | Purpose |
|---|---|
| `src/Hub` | Web API, Blazor UI, services, worker, and persistence |
| `src/Fake` | In-memory Freshservice API fixture server |
| `tests/Hub.Tests` | xUnit and bUnit tests |
| `fixtures` | Synthetic roster |
| `scripts` | Development, administration, and measurement scripts |
| `docs` | Lifecycle, reporting, deployment, and knowledge articles |
