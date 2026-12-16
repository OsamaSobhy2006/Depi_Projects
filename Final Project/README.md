# CampusOne — University Management & Student Engagement Platform

<p align="center">
  <strong>A unified digital campus experience for students, professors, university staff, and administrators.</strong>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Backend-.NET%2010-512BD4?logo=dotnet&logoColor=white" alt=".NET 10" />
  <img src="https://img.shields.io/badge/Frontend-React-61DAFB?logo=react&logoColor=black" alt="React" />
  <img src="https://img.shields.io/badge/Database-SQL%20Server-CC2927?logo=microsoftsqlserver&logoColor=white" alt="SQL Server" />
  <img src="https://img.shields.io/badge/Real--time-SignalR-5C2D91?logo=dotnet&logoColor=white" alt="SignalR" />
  <img src="https://img.shields.io/badge/Build-Vite-646CFF?logo=vite&logoColor=white" alt="Vite" />
</p>

CampusOne is a full-stack university platform that brings essential academic, administrative, communication, and campus-life services into one place. It provides a role-aware experience and a collection of connected modules designed to make everyday university interactions easier to access and manage.

> **Project repository:** [OsamaSobhy2006/Depi_Projects — Final Project](https://github.com/OsamaSobhy2006/Depi_Projects/tree/main/Final%20Project)

---

## Table of Contents

- [Overview](#overview)
- [Main Goals](#main-goals)
- [Features](#features)
- [User Roles and Access](#user-roles-and-access)
- [Technology Stack](#technology-stack)
- [System Architecture](#system-architecture)
- [Repository Structure](#repository-structure)
- [Frontend Application](#frontend-application)
- [Backend Application](#backend-application)
- [Real-Time Communication](#real-time-communication)
- [Database](#database)
- [Getting Started](#getting-started)
- [Configuration](#configuration)
- [Running the Application](#running-the-application)
- [API Overview](#api-overview)
- [Security](#security)
- [Development Notes](#development-notes)
- [Troubleshooting](#troubleshooting)
- [Contributing](#contributing)
- [Acknowledgements](#acknowledgements)

---

## Overview

University life involves many separate activities: finding academic information, following announcements, borrowing books, joining student communities, requesting administrative services, communicating with others, and responding to urgent situations.

CampusOne brings these workflows together through a single web application. The React frontend communicates with a .NET Web API and SQL Server database. Authentication and role-based authorization control access to protected pages and operations, while SignalR supports real-time experiences such as chat and study-room communication.

The application is organized into focused modules so that each university service has a clear place in the overall platform.

## Main Goals

- Provide a central access point for university services and campus information.
- Improve communication between students and university personnel.
- Make common academic and administrative workflows easier to follow.
- Support student collaboration and campus engagement.
- Provide role-specific tools for administrative and operational users.
- Establish a modular full-stack foundation that can be extended with additional services.

## Features

The frontend repository contains the following application areas. Availability of individual actions depends on the signed-in user's role and the backend configuration.

| Module | Description |
|---|---|
| Authentication | Sign-in, protected navigation, forgot/reset-password screens, and account settings. |
| Home | Central dashboard and entry point to the platform. |
| Announcements | Browse university announcements, with publishing and management capabilities for authorized roles. |
| Events | Discover events, register or cancel registration, and access event-management workflows. |
| Clubs | Explore student clubs, join or leave clubs, and provide club-management functionality for authorized users. |
| Study Groups | Study-group area with study-room functionality and real-time room communication. |
| Library | Browse and search books, view book details, access featured books, and manage borrowed-book views. |
| University Services | Browse service categories, view service details, submit requests, and track submitted requests. |
| Service Request Administration | Review university service requests and update their status as an administrator. |
| Campus Map | Map-based campus navigation and location presentation using Leaflet. |
| Emergency | Submit emergency alerts, view active incidents and history, and provide operational status/location updates. |
| Emergency Dashboard | Administrative/staff-facing emergency monitoring and incident-management interface. |
| Chat | Private conversations, message history, and real-time messaging using SignalR. |
| AI Assistant | Dedicated AI-assistant interface. Actual AI capabilities depend on the connected backend/service configuration. |
| Lost & Found | Submit lost/found reports, view reports, retrieve potential matches, submit claims, and resolve reports. |
| Campus Marketplace | Browse products and categories and manage a user's own product listings. |
| Settings | Account/profile-related settings and password-management interface. |
| Admin Dashboard | Administrative overview and user-management operations. |
| Support | Submit support messages and access support workflows exposed by the API. |

## User Roles and Access

The frontend includes role-aware route protection. The role names currently referenced by the frontend include:

- **Student**
- **Professor**
- **Staff**
- **Admin**

Examples of route-level access rules in the frontend:

| Area | Frontend role restriction |
|---|---|
| University Services and My Requests | Student |
| Service Request Administration | Admin |
| Clubs and Marketplace | Student, Admin |
| Study Groups | Student, Professor, Admin |
| Lost & Found | Student, Professor, Staff, Admin |
| Emergency Dashboard | Admin, Staff |
| Admin Dashboard | Admin |

Other authenticated pages are placed behind the protected application layout. These frontend checks improve navigation and user experience; **the backend must independently enforce authorization for every protected API operation.**

## Technology Stack

### Frontend

| Technology | Purpose |
|---|---|
| React 19 | Component-based user interface |
| Vite | Development server and production build tooling |
| React Router | Client-side routing and navigation |
| Bootstrap 5 | Layout and UI styling |
| Bootstrap Icons | Interface icons |
| Lucide React | Additional interface icons |
| React Hot Toast | Toast notifications |
| Leaflet | Interactive maps |
| React Leaflet | React components for Leaflet maps |
| Microsoft SignalR Client | Real-time communication with backend hubs |

### Backend

| Technology | Purpose |
|---|---|
| .NET 10 / ASP.NET Core Web API | Backend application and HTTP API |
| C# | Backend implementation language |
| Entity Framework Core | Object-relational mapping and data access |
| ASP.NET Core Identity | User and role management |
| JWT Bearer Authentication | Token-based API authentication |
| Microsoft SQL Server | Relational database |
| SignalR | Real-time hubs and communication |

The backend solution is organized into separate API, Domain, Infrastructure, and Services projects.

## System Architecture

CampusOne follows a separated frontend/backend architecture:

```text
┌───────────────────────────────────────────────────────────┐
│                    Client / Browser                        │
│                                                           │
│  React 19 + Vite                                          │
│  Pages · Components · Context · Route Guards              │
│  API Service Modules · SignalR Client                      │
└───────────────────────────┬───────────────────────────────┘
                            │
                HTTPS / HTTP│ REST API + SignalR
                            │
┌───────────────────────────▼───────────────────────────────┐
│                 ASP.NET Core Web API                       │
│                       .NET 10                              │
│                                                           │
│  Controllers · Authentication · Authorization             │
│  Application Services · Real-Time Hubs                    │
└───────────────────────────┬───────────────────────────────┘
                            │
┌───────────────────────────▼───────────────────────────────┐
│                  Application Layers                        │
│                                                           │
│  Domain       Infrastructure       Services                │
│  Entities     EF Core / Identity   Business Logic           │
│  Models       Persistence          Application Operations   │
│  Contracts    SQL Server Access    Service Workflows        │
└───────────────────────────┬───────────────────────────────┘
                            │
┌───────────────────────────▼───────────────────────────────┐
│                    SQL Server                              │
│             Persistent application data                    │
└───────────────────────────────────────────────────────────┘
```

### Architectural responsibilities

- **Frontend:** Renders the user interface, handles client-side navigation, maintains the authentication session, calls backend endpoints, and connects to real-time hubs.
- **API:** Exposes HTTP endpoints, validates requests, applies authentication and authorization, and coordinates application operations.
- **Domain:** Holds core application entities and domain-level concepts.
- **Infrastructure:** Handles persistence and infrastructure integrations, including Entity Framework Core and Identity storage.
- **Services:** Contains application/business operations used by the API.
- **Database:** Stores persistent users and application data.

## Repository Structure

The project is maintained in the `Depi_Projects` repository under `Final Project`. The frontend was supplied as a separate source archive and is intended to sit alongside the backend project.

### Backend

The backend solution uses the following project layout:

```text
Final Project/
├── CampusOne.slnx
└── src/
    ├── CampusOne.API/
    ├── CampusOne.Application/
    ├── CampusOne.Domain/
    ├── CampusOne.Infrastructure/
    └── CampusOne.Services/
```

### Frontend

The frontend source archive contains this structure:

```text
CampusOne Frontend/
├── public/                         # Static public assets, if present
├── src/
│   ├── assets/                     # Images and visual assets
│   ├── components/
│   │   ├── Common/
│   │   ├── Dashboard/
│   │   ├── Login/
│   │   └── Welcome/
│   ├── context/
│   │   └── LanguageContext.jsx
│   ├── pages/
│   │   ├── Admin/
│   │   ├── AIAssistant/
│   │   ├── Announcements/
│   │   ├── Auth/
│   │   ├── CampusMap/
│   │   ├── Chat/
│   │   ├── Clubs/
│   │   ├── Emergency/
│   │   ├── Events/
│   │   ├── Home/
│   │   ├── Library/
│   │   ├── LostFound/
│   │   ├── Sales/
│   │   ├── Settings/
│   │   ├── StudyGroups/
│   │   └── UniversityServices/
│   ├── services/                   # HTTP API and SignalR clients
│   ├── utils/                      # Shared utilities
│   ├── App.jsx                     # Application route definitions
│   ├── main.jsx                    # React entry point
│   └── index.css
├── index.html
├── package.json
└── vite.config.js
```

## Frontend Application

### Routing and layout

The application uses React Router with a browser-based router. Its route structure separates:

- Public routes for welcome, login, and password recovery.
- Protected routes that require an authenticated session.
- Role-restricted routes for specific university roles.
- A shared dashboard layout for the authenticated application.

The route guards are implemented in `ProtectedRoute`, `PublicRoute`, and `RoleRoute`. The shared dashboard is composed through `DashboardLayout`, with reusable navigation components.

### Frontend service layer

Backend communication is separated into service modules under `src/services/`. This keeps API calls out of most presentation components and provides a focused place to maintain endpoint integrations.

Examples include:

- `authService.js`
- `adminService.js`
- `announcementsService.js`
- `chatService.js`
- `clubsService.js`
- `emergencyService.js`
- `eventsService.js`
- `libraryService.js`
- `lostAndFoundService.js`
- `salesService.js`
- `supportService.js`
- `universityServicesService.js`
- `signalRService.js`
- `studyRoomSignalR.js`

### Language support

The frontend includes a `LanguageContext` and a reusable language-switching component. The interface is structured to support language-aware presentation.

## Backend Application

The backend is an ASP.NET Core Web API built with .NET 10. Its solution is divided into four projects:

- **CampusOne.API** — application entry point and HTTP API.
- **CampusOne.Domain** — domain entities and core concepts.
- **CampusOne.Infrastructure** — database access, persistence, and infrastructure concerns.
- **CampusOne.Services** — application services and business operations.

The API uses ASP.NET Core Identity for user and role management, JWT bearer tokens for authenticated requests, and Entity Framework Core with SQL Server for persistence.

> The backend repository is the source of truth for its controllers, request/response contracts, and exact endpoint definitions. The API overview below lists routes directly referenced by the supplied frontend service code; it is not a replacement for generated API/Swagger documentation.

## Real-Time Communication

The frontend uses the Microsoft SignalR client to connect to backend hubs.

The supplied frontend code references these hub paths:

| Hub | Purpose |
|---|---|
| `/hubs/chat` | Real-time private conversation messaging |
| `/hubs/study-room` | Study-room membership and WebRTC signaling events |
| `/hubs/emergency` | Emergency-related real-time communication |

The chat client supports joining and leaving conversations and rejoining active conversations after a successful reconnection. The study-room client exposes room join/leave operations and signaling methods for WebRTC offers, answers, and ICE candidates.

The emergency client creates an authenticated SignalR connection and enables automatic reconnection.

> WebRTC signaling support is visible in the frontend client. A successful peer-to-peer media session also requires the corresponding backend signaling behavior and client-side peer connection configuration.

## Database

CampusOne uses Microsoft SQL Server as its relational database and Entity Framework Core for data access and schema migrations.

The backend uses ASP.NET Core Identity with a custom `ApplicationUser` type and role-based identity configuration.

### Local SQL Server example

A local SQL Server Express connection string can follow this pattern:

```text
Server=YOUR_SQL_SERVER_INSTANCE;
Database=CampusOne;
Trusted_Connection=True;
TrustServerCertificate=True;
```

Replace `YOUR_SQL_SERVER_INSTANCE` with the SQL Server instance installed on your machine. Configure the actual connection string through the backend's local configuration or environment-specific secret configuration. Do not commit credentials or production connection strings.

## Getting Started

### Prerequisites

Install the following before running the application:

- .NET 10 SDK
- Node.js (a version compatible with the installed Vite release)
- npm
- Microsoft SQL Server (local SQL Server or an appropriately configured remote instance)
- Git

### 1. Clone the repository

```bash
git clone https://github.com/OsamaSobhy2006/Depi_Projects.git
cd Depi_Projects
```

Open the `Final Project` directory containing `CampusOne.slnx`.

### 2. Configure the database

1. Make sure your SQL Server instance is running.
2. Create or select the `CampusOne` database.
3. Configure the backend connection string in the appropriate local configuration source.
4. Apply the Entity Framework Core migrations using the migration setup in the backend project.

The exact migration command and startup project depend on the current backend configuration. Use the solution's configured migrations project and startup project.

### 3. Configure and run the backend

Open the solution:

```bash
dotnet restore
dotnet build
```

Run the API project:

```bash
dotnet run --project src/CampusOne.API
```

The API's local launch URL is determined by its ASP.NET Core launch settings. The frontend must use the matching API base URL.

### 4. Configure and run the frontend

Open a terminal in the frontend directory:

```bash
cd "CampusOne Frontend"
npm install
```

Create a local `.env` file in the frontend root (next to `package.json`) and configure the API URL:

```env
VITE_API_BASE_URL=https://localhost:7125
```

Use the actual URL and port printed by the backend when it starts. The value above is an example of the local HTTPS URL used during development; change it if your launch settings differ.

Start the Vite development server:

```bash
npm run dev
```

Vite prints the local frontend URL in the terminal. Open that address in your browser.

## Configuration

### Frontend environment variable

| Variable | Required | Description |
|---|---:|---|
| `VITE_API_BASE_URL` | Yes | Base URL of the running CampusOne backend API. |

Vite exposes variables prefixed with `VITE_` to frontend code. **Never place passwords, private API keys, database credentials, signing secrets, or other server-side secrets in frontend environment variables.** Values in frontend environment variables are bundled into client-accessible code.

### Backend configuration

Configure backend settings using the ASP.NET Core configuration system and the project's environment-specific configuration files or user secrets.

At minimum, provide:

- SQL Server connection string.
- JWT authentication settings required by the API.
- Any external-service configuration required by the modules you intend to run.

Do not copy production secrets into this README or commit them to source control.

## Running the Application

For local development, use two terminals.

**Terminal 1 — Backend**

```bash
cd "Final Project"
dotnet run --project src/CampusOne.API
```

**Terminal 2 — Frontend**

```bash
cd "CampusOne Frontend"
npm run dev
```

### Frontend quality checks

Run the available frontend scripts:

```bash
npm run lint
npm run build
npm run preview
```

- `npm run lint` runs ESLint.
- `npm run build` creates the production frontend build.
- `npm run preview` serves the generated build locally for preview.

## API Overview

The following routes are referenced by the frontend service modules. They are grouped by feature to help developers locate the corresponding backend controllers.

| Feature | Example API routes used by the frontend |
|---|---|
| Authentication | `POST /Auth/login`, `GET /Auth/me` |
| Admin | `/Admin/overview`, `/Admin/users` |
| Announcements | `/Announcements` |
| Events | `/Events`, `/Events/manage`, `/Events/my` |
| Clubs | `/Clubs`, `/Clubs/my` |
| Library | `/Books/featured`, `/Books/search`, `/Books/{id}` |
| University Services | `/Services/categories`, `/Services/category/{categoryId}`, `/Services/{id}` |
| Service Requests | `/ServiceRequests`, `/ServiceRequests/my-requests`, `/ServiceRequests/all` |
| Chat | `/Chat/users`, `/Chat/conversations`, `/Chat/conversations/{id}/messages` |
| Lost & Found | `/LostAndFound/reports`, `/LostAndFound/claims` |
| Marketplace | `/Categories`, `/Products`, `/Products/mine` |
| Support | `/support`, `/support/my` |
| Emergency | `/emergency/trigger`, `/emergency/active`, `/emergency/history` |

For complete request schemas, response models, status codes, and authorization requirements, refer to the backend API implementation and its configured Swagger/OpenAPI documentation, if enabled.

## Security

- Protected frontend routes require an authenticated session.
- API requests use JWT bearer authentication where required.
- The frontend stores the access token and related session details in browser `localStorage`.
- Role-based frontend route guards control access to role-specific screens.
- Backend authorization must be treated as the security boundary; hiding a frontend route is not sufficient to secure an API.
- Keep secrets and database credentials out of the frontend and out of Git.
- Use HTTPS for deployed environments.
- Use appropriately restricted CORS origins when configuring the backend for deployment.

## Development Notes

- Keep API calls in the relevant service modules under `src/services/`.
- Keep shared UI elements in `src/components/`.
- Keep feature screens organized under `src/pages/`.
- Add new protected pages to the route configuration and apply the appropriate route guard.
- When adding a new backend feature, keep domain, infrastructure, service, and API responsibilities separated.
- Coordinate API contract changes between frontend service modules and backend endpoints.
- Test role-specific behavior with accounts assigned to the intended roles.

## Troubleshooting

### Frontend cannot connect to the API

- Confirm the backend is running.
- Check `VITE_API_BASE_URL` in the frontend `.env` file.
- Make sure the URL and port match the backend launch output.
- Restart Vite after changing environment variables.

### Browser reports a CORS error

Configure CORS in the ASP.NET Core backend to allow the exact frontend development origin. Do not use an unrestricted production CORS policy.

### HTTPS certificate warning or connection failure

For local ASP.NET Core HTTPS development, trust the development certificate using the .NET development-certificate tooling and restart the API.

### API returns 401 Unauthorized

- Sign in again and confirm the access token is present and not expired.
- Verify that the frontend is calling the correct backend environment.
- Confirm that the API's JWT validation settings match its token issuer and signing configuration.

### API returns 403 Forbidden

The signed-in user may not have the role or permission required by that operation. Verify the assigned backend role and the endpoint's authorization policy.

### Real-time connection does not start

- Confirm the backend hub is mapped and available at the expected path.
- Check that the API base URL is correct.
- Confirm the access token is supplied to the SignalR connection.
- Check the browser console and backend logs for connection errors.

## Contributing

Contributions and improvements are welcome.

1. Create a feature branch from the current development branch.
2. Keep changes focused on one feature or fix.
3. Follow the existing frontend and backend project organization.
4. Test the affected functionality before opening a pull request.
5. Include a clear description of the change and any relevant screenshots or API contract updates.

## Acknowledgements

Developed as a final project under the **Digital Egypt Pioneers Initiative (DEPI)**.

Built through collaborative work across frontend development, backend development, database design, and system integration.

---

<p align="center">
  <strong>CampusOne — Bringing the University Experience Together.</strong>
</p>
