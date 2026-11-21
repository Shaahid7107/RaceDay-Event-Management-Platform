# RaceDay SA — Full-Stack Event Management Platform

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC%20%26%20Web%20API-512BD4?logo=dotnet&logoColor=white)
![SQL Server](https://img.shields.io/badge/Database-SQL%20Server%20%7C%20EF%20Core-CC2927?logo=microsoftsqlserver&logoColor=white)
![Azure Blob Storage](https://img.shields.io/badge/Cloud-Azure%20Blob%20Storage-0078D4?logo=microsoftazure&logoColor=white)
![Docker](https://img.shields.io/badge/Container-Docker-2496ED?logo=docker&logoColor=white)
![xUnit](https://img.shields.io/badge/Testing-xUnit%20(13%20Tests)-2ECC71)
![CI/CD](https://github.com/Shaahid7107/RaceDay-Event-Management-Platform/actions/workflows/ci.yml/badge.svg)

**RaceDay SA** is a full-stack, cloud-integrated, containerised web platform built for the South African road running, walking, and cycling community. It enables **Event Organisers** to manage races, categories, participant enrolments, and official results, while **Participants** can browse and filter upcoming events, enrol in categories, track their race history, and manage their athlete profiles.

---

## Architecture Overview

RaceDay follows a strict decoupled client-server architecture:

```text
[ Browser ] --> [ RaceDayMVC (ASP.NET Core MVC) ] --HttpClient--> [ RaceDayAPI (RESTful Web API) ]
                        |                                                 |--> [ SQL Server (EF Core Code-First) ]
                 Session Auth &                                           +--> [ Azure Blob Storage (Azure.Storage.Blobs) ]
                 Role Navigation
```

* **Zero Direct Database Access in MVC:** `RaceDayMVC` contains no database context or duplicated business logic. Every read, write, authentication request, and file upload flows through a typed `HttpClient` wrapper (`Services/RaceDayApiClient.cs`) to `RaceDayAPI`.
* **Cloud Media Storage via API:** Event banners and athlete profile pictures are posted as `multipart/form-data` from MVC to `RaceDayAPI` (`FilesController` -> `BlobStorageService`), stored via the `Azure.Storage.Blobs` SDK (with a local fallback container for offline/containerised evaluation), and persisted as URLs in SQL Server.
* **Containerised Deployment:** Packaged with a multi-stage `Dockerfile` and `docker-compose.yml` for reproducible container execution on port `8080`.

---

## Role-Based Access Control (RBAC)

Authentication is handled via `AccountController` against the API with hashed password storage and `HttpContext.Session` state (`UserID`, `UserRole`, `UserName`, `ProfileImageUrl`). Unauthenticated requests to protected routes redirect automatically to `/Account/Login`, and `_Layout.cshtml` renders distinct navigation menus per role:

| Role | Capabilities |
| :--- | :--- |
| **Organiser** | View summary dashboard (total events, enrolment counts, upcoming dates), full CRUD for race events (`Run`, `Walk`, `Cycle`) with banner uploads, manage age/distance categories, review participant enrolments with colour-coded status badges (`Confirmed` / `Pending`), and publish official finish times & positions. |
| **Participant** | Browse and filter upcoming events by keyword or event type, inspect event banners and categories, enrol immediately into a race category, track personal enrolment statuses, view personal race results (`HH:MM:SS` & finishing rank), and update profile details & profile picture. |

---

## RESTful API Endpoints

Interactive OpenAPI/Swagger documentation is available locally at `http://localhost:5037/swagger` when running `RaceDayAPI`.

| Resource | Method | Route | Role Required | Description |
| :--- | :--- | :--- | :--- | :--- |
| **Auth** | `POST` | `/api/users/register` | Public | Register a new Organiser or Participant account (hashed password). |
| **Auth** | `POST` | `/api/users/login` | Public | Authenticate credentials and establish session role state. |
| **Events** | `GET` | `/api/events` | Organiser / Participant | Retrieve all race events with types and categories. |
| **Events** | `GET` | `/api/events/{id}` | Organiser / Participant | Retrieve full details for a specific race event. |
| **Events** | `POST` | `/api/events` | Organiser | Create a new race event (`Run`, `Walk`, or `Cycle`). |
| **Events** | `PUT` / `DELETE` | `/api/events/{id}` | Organiser | Update or delete an existing race event. |
| **Categories** | `GET` | `/api/categories` | Organiser / Participant | Retrieve all race categories across events. |
| **Categories** | `GET` | `/api/categories/event/{eventId}` | Organiser / Participant | Retrieve available age/distance categories for a specific event. |
| **Categories** | `POST` | `/api/categories` | Organiser | Add an age or distance category to an event. |
| **Enrolments** | `POST` | `/api/enrolments` | Participant | Enrol an authenticated Participant into an event category. |
| **Enrolments** | `GET` | `/api/enrolments/user/{id}` | Authenticated | Retrieve all race enrolments for a specific Participant. |
| **Enrolments** | `GET` | `/api/enrolments/event/{eventId}` | Organiser | Retrieve all Participant enrolments for a specific event. |
| **Results** | `POST` / `GET` | `/api/results` | Organiser / Participant | Publish official race finish times/positions and view personal race history. |
| **Files** | `POST` | `/api/files/upload` | Authenticated | Upload event banner or profile image via `BlobStorageService` and return blob URL. |

---

## Repository Structure

```text
RaceDay-Event-Management-Platform/
├── .github/workflows/ci.yml   # Automated GitHub Actions build & xUnit test pipeline
├── docs/                      # Architecture & database design artifacts
│   ├── API_Endpoint_Plan.md   # Full REST API specification table
│   ├── RaceDay_Schema.sql     # SQL Server DDL & seed script
│   └── ...                    # Entity Relationship Diagram (ERD)
├── RaceDayAPI/                # ASP.NET Core RESTful Web API, EF Core DbContext & BlobStorageService
├── RaceDayAPI.Tests/          # 13 automated xUnit tests (Auth, RBAC, Events, Enrolments, Blob Storage)
├── RaceDayMVC/                # ASP.NET Core MVC web frontend consuming RaceDayAPI via HttpClient
├── Dockerfile                 # Multi-stage Docker build for RaceDayMVC
├── docker-compose.yml         # Container orchestration configuration
└── RaceDayAPI.slnx            # .NET solution file
```

* **Database Design & API Specs:** See [`/docs`](./docs) for the Entity Relationship Diagram (ERD), [`API_Endpoint_Plan.md`](./docs/API_Endpoint_Plan.md), and [`RaceDay_Schema.sql`](./docs/RaceDay_Schema.sql).

---

## Running with Docker

### Single-Command Build & Run
```bash
docker build -t raceday-mvc . && docker run -d -p 8080:8080 --name raceday-app raceday-mvc
```

### Or via Docker Compose
```bash
docker compose up -d --build
```
Once running, open **`http://localhost:8080`** in your browser.

---

## Local Development & Automated Testing

### Prerequisites
* [.NET 10 SDK](https://dotnet.microsoft.com/download)
* SQL Server / LocalDB (optional if using the default seeded configuration)
* Docker Desktop (optional for containerised run)

### 1. Clone the Repository
```bash
git clone https://github.com/Shaahid7107/RaceDay-Event-Management-Platform.git
cd RaceDay-Event-Management-Platform
```

### 2. Run the REST API (`http://localhost:5037`)
```bash
dotnet run --project RaceDayAPI/RaceDayAPI.csproj
```

### 3. Run the MVC Web Application (`http://localhost:5150`)
Open a second terminal and run:
```bash
dotnet run --project RaceDayMVC/RaceDayMVC.csproj --urls "http://localhost:5150"
```

### 4. Demo Seeded Accounts
| Role | Email | Password |
| :--- | :--- | :--- |
| **Organiser** | `stacey@raceday.com` | `Password123` |
| **Participant** | `alice@gmail.com` | `Password123` |

### 5. Run the Automated Unit Test Suite
```bash
dotnet test
```
Covers 13 xUnit test cases across authentication, role-based access rejection, event CRUD, enrolments, results, and Azure Blob Storage integration.

---

## Application Screenshots


### Login & Role Authentication
<img width="1532" height="940" alt="Screenshot 2026-11-18 180512" src="https://github.com/user-attachments/assets/53952c2c-06d9-4198-bd4c-710f5b9db1f3" />


### Event Organiser Dashboard
<img width="1535" height="938" alt="Screenshot 2026-11-18 180533" src="https://github.com/user-attachments/assets/11fb32ce-ceeb-470b-82a8-ee76e83a6f31" />


### Participant Upcoming Events Portal
<img width="1535" height="942" alt="Screenshot 2026-11-18 180658" src="https://github.com/user-attachments/assets/5b424ec7-0237-4f73-927c-3d20b9f7ad2a" />


### Participant Enrolled Events & Status Tracking
<img width="1535" height="929" alt="Screenshot 2026-11-18 180750" src="https://github.com/user-attachments/assets/6b8ce534-ad72-468d-9f96-bb6aa8be419c" />


