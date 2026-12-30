# CheckInNow API

Backend for a conference platform. Organizers create conferences, set up rooms and speakers and build the agenda. Participants register, get a ticket, plan which sessions to attend and rate them afterwards. Door staff check participants in by ticket code, and organizers see attendance and rating statistics.

## What it does

- **Accounts:** registration with email confirmation, login, Google login, JWT with refresh tokens, password reset. Roles: `User`, `Organizer`, `Admin`.
- **Conferences:** organizers create and manage their own conferences (soft delete). Listing and details are public, with search and upcoming/past filters. Conference dates cannot be changed so that existing sessions fall outside them. Cancelling a conference emails its participants.
- **Rooms and speakers:** every conference has its own rooms and speakers (soft delete, blocked while they have sessions).
- **Sessions (agenda):** a session is one talk with a room, a speaker and a time slot. It must be within the conference dates, the room and the speaker must belong to the same conference, and sessions cannot overlap in the same room or for the same speaker. The room overlap rule is also enforced by a PostgreSQL exclusion constraint.
- **Registrations and tickets:** participants register until the conference starts and within the participant limit, get a ticket code and can cancel.
- **Personal plan:** participants add sessions to their plan and get a warning about overlapping sessions.
- **Check-in:** the owner or door staff assigned to the conference scan the ticket at the entrance and at each session. A ticket is used once per conference and once per session.
- **Ratings:** participants rate sessions they attended (1–5) after the session has ended and can change their rating.
- **Statistics:** the owner sees registrations, attendance and per-session attendance with average ratings.
- **Administration:** the admin grants or removes the organizer role, bans users (a banned organizer's upcoming conferences are cancelled) and reads application logs from Grafana Loki.

## Tech stack

.NET 10 with Minimal APIs, Clean Architecture (Domain, Application, Infrastructure, Api), CQRS with MediatR, domain events processed through a transactional outbox, FluentValidation and a `Result` type for errors, EF Core with PostgreSQL, HybridCache with Redis, ASP.NET Identity with JWT, Data Protection keys stored in the database (encrypted with Azure Key Vault when configured), Scalar for API docs, Serilog, .NET Aspire with OpenTelemetry, xUnit v3 with FluentAssertions, NSubstitute and NetArchTest. Package versions are managed centrally in `Directory.Packages.props`.

Architecture decisions are described in [docs/adr](docs/adr), the domain model in [docs/event-storming](docs/event-storming).

## Getting started

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and [Docker](https://www.docker.com/products/docker-desktop/).

### Run with Aspire (recommended)

```bash
cd src/AppHost
dotnet run
```

This starts PostgreSQL (with pgAdmin), Redis (with RedisInsight), Mailpit for emails and the API. The API applies migrations and seeds sample data on startup. The Aspire Dashboard URL is printed in the console; it shows logs, traces and metrics.

AppHost needs two parameters, `jwt-secret` and `google-client-id`. The dashboard asks for them on the first run, or you can set them with `dotnet user-secrets` in `src/AppHost` (`Parameters:jwt-secret`, `Parameters:google-client-id`).

Optional parameters, only needed to test these integrations locally:

- `loki-url`, `loki-user`, `loki-token`, `loki-service-name`: send logs to Grafana Loki and read them in the admin log viewer.
- `dataprotection-keyvault-key-id`: encrypt Data Protection keys with an Azure Key Vault key (requires an Azure login, e.g. `az login`).

### Run with Docker Compose

```bash
cp .env.example .env
docker compose up --build
```

Fill in `.env` first (database credentials, `Jwt__Secret`, `Authentication__Google__ClientId`). The API is available at `http://localhost:8080` and emails can be read in Mailpit on the port set in `MAILPIT_PORT`. This setup has no Aspire Dashboard.

### API docs

Scalar is available at `https://localhost:7200/scalar/v1` with Aspire and at `http://localhost:8080/scalar/v1` with Docker Compose. Outside `Development` it is disabled unless `Scalar__Enabled` is set to `true`.

### Seeded accounts

- `admin@example.dev` / `Admin123!` (Admin)
- `organizer@example.dev` / `Organizer123!` (Organizer)
- `organizer2@example.dev` / `Organizer123!` (Organizer)
- `participant1@example.dev` … `participant6@example.dev` / `Participant123!` (User)

The seeder also adds sample conferences with rooms, speakers, sessions and registrations. "Past Conference (finished)" (owned by `organizer2@example.dev`) has check-ins and ratings, so its statistics can be viewed right away.

### Deployed environments

Sample data is seeded only in `Development`. In any environment the API creates the `Admin`, `User` and `Organizer` roles on startup, and creates an admin account from configuration if it does not exist yet:

- `Admin__Email`
- `Admin__Password` (must meet the Identity password rules)

To expose the API docs (OpenAPI and Scalar) outside `Development`, also set `Scalar__Enabled` to `true`.

Set them in the App Service settings of the production instance. The password is only used to create the account, so changing it later in the app is not overwritten on restart. Migrations are applied by the `deploy-to-prod` workflow before the new image is deployed.

## Tests

```bash
cd src
dotnet test CheckInNow.slnx
```

Unit tests cover the handlers and validators, architecture tests check the dependency rules between layers.
