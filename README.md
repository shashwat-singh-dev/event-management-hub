<div align="center">

# EventHub

**Create, publish, book and measure events, with seats that can never be oversold.**

[![Live](https://img.shields.io/badge/Live_demo-ems--shashwat.azurewebsites.net-4338CA?style=for-the-badge&logo=microsoftazure&logoColor=white)](https://ems-shashwat.azurewebsites.net)

[![CI](https://github.com/shashwat-singh-dev/wipro-event-management/actions/workflows/ci.yml/badge.svg)](https://github.com/shashwat-singh-dev/wipro-event-management/actions/workflows/ci.yml)
[![Deploy](https://github.com/shashwat-singh-dev/wipro-event-management/actions/workflows/deploy.yml/badge.svg)](https://github.com/shashwat-singh-dev/wipro-event-management/actions/workflows/deploy.yml)

![React](https://img.shields.io/badge/React-20232A?logo=react&logoColor=61DAFB)
![Vite](https://img.shields.io/badge/Vite-646CFF?logo=vite&logoColor=white)
![JavaScript](https://img.shields.io/badge/JavaScript-F7DF1E?logo=javascript&logoColor=black)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core_.NET_10-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?logo=csharp&logoColor=white)
![EF Core](https://img.shields.io/badge/EF_Core-512BD4?logo=dotnet&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL_Server-CC2927?logo=microsoftsqlserver&logoColor=white)
![JWT](https://img.shields.io/badge/JWT-000000?logo=jsonwebtokens&logoColor=white)
![GitHub Actions](https://img.shields.io/badge/GitHub_Actions-2088FF?logo=githubactions&logoColor=white)
![Azure](https://img.shields.io/badge/Azure-0078D4?logo=microsoftazure&logoColor=white)

[Live app](https://ems-shashwat.azurewebsites.net) · [Features](#features) · [Architecture](#architecture) · [Getting started](#getting-started) · [CI/CD](#cicd-and-azure-deployment)

</div>

> Wipro COE .NET capstone project. Full-stack: React front end, ASP.NET Core Web API, SQL Server, deployed on Microsoft Azure through GitHub Actions.

---

## Overview

| | |
|---|---|
| **Problem** | Events run on spreadsheets and chat groups: nobody knows how many seats are left, people register twice, events get overbooked, cancelled seats are wasted, and attendance is never recorded. |
| **Solution** | EventHub is one platform where organisers publish events, participants book them, the database enforces capacity, waitlists hand freed seats to the next person, and organisers record attendance and review reports. |

## Features

<table>
<tr>
<td width="50%" valign="top">

**Role-based authentication**
ASP.NET Core Identity with JWT. Password policy, lockout after 5 failed attempts, and roles enforced on the server.

**Event management**
Create, edit, publish, unpublish, complete, cancel and delete events, with categories.

**Booking and cancellation**
One confirmed booking per user per event. Cancellation is blocked once the event has started.

**Capacity management**
An atomic seat reservation plus database CHECK constraints make overbooking impossible, even under concurrent requests.

</td>
<td width="50%" valign="top">

**Waitlist with automatic promotion**
Full events open a queue. A cancellation hands the seat to the oldest waiting person, who is notified.

**Notifications**
In-app notifications for booking, cancellation, waitlist and event cancellation, with an unread badge.

**Attendance tracking**
Organisers mark confirmed participants Present or Absent, individually or in bulk, with live counters.

**Reports and CSV export**
Fill, cancellation and attendance rates per event, organiser statistics, and a CSV download that neutralises spreadsheet formulas.

</td>
</tr>
</table>

## User roles

| Capability | Participant | Organiser | Super Admin |
|---|:---:|:---:|:---:|
| Register, log in, edit profile | ✔ | ✔ | ✔ |
| Browse events, book, cancel, join waitlist, notifications | ✔ | | |
| Create and manage events and categories | | ✔ own events | ✔ any |
| Participants, attendance, CSV, reports | | ✔ own events | ✔ any |
| User, role and account management (API) | | | ✔ |

Public registration only creates Participants; Organisers and Super Admins are created or promoted by a Super Admin.

> **Status:** the Super Admin endpoints are implemented and tested, but the Super Admin screens in the web UI are placeholders for a later stage.

## Technology stack

| Layer | Technology |
|---|---|
| Front end | React, Vite, JavaScript (JSX), React Router, Axios, custom CSS design system |
| Back end | ASP.NET Core Web API (.NET 10), C#, Clean Architecture (Domain, Application, Infrastructure, Api) |
| Auth | ASP.NET Core Identity, JWT bearer tokens |
| Data | Entity Framework Core, SQL Server locally, Azure SQL Database in production |
| Tests | xUnit, PowerShell API smoke tests |
| DevOps | Git and GitHub, GitHub Actions |
| Cloud | Azure App Service (Linux), Azure SQL Database |

## Architecture

In production a single App Service serves both the compiled React app and the API, so no CORS setup is needed.

```mermaid
flowchart LR
  U([Browser]) -->|HTTPS| APP
  subgraph AZ["Azure App Service (.NET 10)"]
    APP["ASP.NET Core"] --> SPA["React build in wwwroot"]
    APP --> API["/api controllers"]
    API --> AUTH["Identity + JWT<br/>role authorization"]
    API --> SVC["Services (business rules)"]
    SVC --> EF["EF Core"]
  end
  EF --> DB[("Azure SQL Database")]
```

Backend projects: `Domain` (entities and rules) ← `Application` (DTOs, interfaces) ← `Infrastructure` (EF Core, Identity, services, seeding) ← `Api` (controllers, middleware, startup).

<details>
<summary><b>How overbooking is prevented</b></summary>

1. A transaction runs `UPDATE Events SET ConfirmedCount = ConfirmedCount + 1 WHERE Id = @id AND Status = Published AND ConfirmedCount < Capacity`. No row updated means the event is full.
2. A filtered unique index allows one *Confirmed* booking per user per event.
3. CHECK constraints keep `ConfirmedCount` between 0 and `Capacity`.
4. On cancellation the oldest waiting person is promoted atomically, and the seat count stays unchanged so nobody can jump the queue.

</details>

## Screenshots

<!-- Add the image files listed in docs/screenshots/README or the checklist, then these render. -->

| Home | Browse events |
|:---:|:---:|
| ![Home](docs/screenshots/01-home.png) | ![Browse events](docs/screenshots/02-browse-events.png) |

| Event details and waitlist | My bookings |
|:---:|:---:|
| ![Event details](docs/screenshots/03-event-details.png) | ![My bookings](docs/screenshots/04-my-bookings.png) |

| Create event | Participants and attendance |
|:---:|:---:|
| ![Create event](docs/screenshots/05-create-event.png) | ![Attendance](docs/screenshots/06-attendance.png) |

| Reports |
|:---:|
| ![Reports](docs/screenshots/07-reports.png) |

## Application workflow

**Participant**
1. Register (creates a Participant account) and log in.
2. Browse events with search, category, date and availability filters.
3. Open an event and book a seat. If it is full, join the waitlist and see your position.
4. Receive notifications, review **My bookings**, and cancel if plans change. A freed seat goes to the next person in the queue.

**Organiser**
1. Create an event (starts as Draft), then publish it.
2. Watch bookings fill the seats meter. Edit, unpublish (only with no bookings), complete or cancel the event.
3. Open **Participants and attendance**, search and filter registrants, mark Present or Absent individually or in bulk.
4. Open **Reports** for statistics and download the participant CSV.

## CI/CD and Azure deployment

```mermaid
flowchart LR
  A[Feature branch] --> B[Pull request]
  B --> C["CI: build, test, lint"]
  C --> D[Merge to main]
  D --> E["Deploy workflow"]
  E --> F["Azure App Service"]
  F --> G["/health check"]
```

| Workflow | Trigger | What it does |
|---|---|---|
| [`ci.yml`](.github/workflows/ci.yml) | Pull request and push to `main` | **Backend:** restore, Release build, `dotnet test`. **Frontend:** Node 22, `npm ci`, `npm run lint`, `npm run build`, upload `dist`. |
| [`deploy.yml`](.github/workflows/deploy.yml) | Push to `main`, manual | Builds React, copies it into the API `wwwroot`, publishes the API, deploys to the App Service with a publish-profile secret, then waits for `/health` to return 200. |

**Deployed and running:** https://ems-shashwat.azurewebsites.net

Azure resources: resource group `ems-rg`, App Service plan `ems-plan` (Linux, Free F1), web app `ems-shashwat`, Azure SQL server `ems-sql-shashwat` with database `EventManagementDb` (free offer). Secrets live in GitHub secrets and App Service settings, never in the repository. EF Core migrations are applied automatically on start-up.

> The free tiers have cold starts and the free database can auto-pause, so the first request after a quiet period may be slow.

## Getting started

**Prerequisites:** .NET 10 SDK, Node.js (22 recommended) with npm, SQL Server (local instance), Git.

```bash
git clone https://github.com/shashwat-singh-dev/wipro-event-management.git
cd wipro-event-management
```

**1. Configure secrets** (never commit these; choose your own values)

```bash
cd backend/src/EventManagement.Api
dotnet user-secrets set "Jwt:SecretKey" "<random string, 32+ characters>"
dotnet user-secrets set "Seed:AdminPassword" "<admin password>"
dotnet user-secrets set "Seed:DemoPassword" "<demo accounts password>"
```

The local connection string is in `appsettings.Development.json` (no secrets).

**2. Run the API.** Migrations are applied and data is seeded automatically on first start.

```bash
dotnet run --urls http://localhost:5080
```

**3. Run the front end** (second terminal). Vite proxies `/api` to port 5080.

```bash
cd frontend
npm install
npm run dev        # http://localhost:5173
```

Seeded accounts (created only when their password is set): `admin@example.com` (Super Admin), `organiser@example.com`, `participant@example.com`.

## Project structure

```text
wipro-event-management/
├── .github/workflows/        ci.yml, deploy.yml
├── backend/
│   ├── src/
│   │   ├── EventManagement.Api/             controllers, auth, middleware
│   │   ├── EventManagement.Application/     DTOs, interfaces
│   │   ├── EventManagement.Infrastructure/  EF Core, Identity, services, seeding
│   │   └── EventManagement.Domain/          entities and business rules
│   ├── tests/EventManagement.Tests/         xUnit tests
│   └── scripts/                             PowerShell smoke tests
└── frontend/                                React + Vite (src/, package.json)
```

## Testing

| Level | Coverage | Result |
|---|---|---|
| Unit tests (xUnit) | Domain rules: event validation, publish/unpublish/cancel, capacity, booking state | 18 passing, run in CI |
| API smoke tests (`backend/scripts`, run manually) | Auth, events, bookings (10 users racing for 3 seats, duplicate requests, waitlist promotion), organiser tools (attendance, reports, CSV), admin | All checks passing |
| Front end | ESLint and production build in CI; manual end-to-end testing of every participant and organiser screen | Passing |

There are no automated front-end tests yet.

## Future improvements

- Super Admin screens on top of the existing admin API
- Front-end automated tests, and API smoke tests in CI
- E-mail notifications, event reminders and a forgot-password flow
- Promote waitlisted people when an organiser raises capacity
- HTTP-only cookie sessions and passwordless (OIDC) deployment to Azure

---

<div align="center">

Built with React, ASP.NET Core, SQL Server and Azure · [Live application](https://ems-shashwat.azurewebsites.net)

</div>
