# EmailAndPdfReader

A .NET 10 backend service that polls an IMAP mailbox for incoming emails, persists them to PostgreSQL, reliably dispatches events through a transactional outbox and RabbitMQ, generates local AI summaries using Ollama, and exposes mailboxes, messages, and summaries over a REST API.

---

## Table of Contents

- [Overview & Data Flow](#overview--data-flow)
- [Architectural Decisions](#architectural-decisions)
- [Tech Stack](#tech-stack)
- [Project Structure](#project-structure)
- [Database Schema](#database-schema)
- [Getting Started](#getting-started)
  - [Prerequisites](#prerequisites)
  - [1. Configure Environment Variables](#1-configure-environment-variables)
  - [2. Start Infrastructure (PostgreSQL & RabbitMQ)](#2-start-infrastructure-postgresql--rabbitmq)
  - [3. Set Up Ollama](#3-set-up-ollama)
  - [4. Run Database Migrations](#4-run-database-migrations)
  - [5. Run the API](#5-run-the-api)
- [API Reference](#api-reference)
- [Known Limitations & Roadmap](#known-limitations--roadmap)

---

## Overview & Data Flow

The application runs three coordinated background workers alongside an ASP.NET Core Web API:

```mermaid
flowchart LR
    IMAP[(IMAP Mailbox)] -->|Poll every 5m| Poller[MailboxPoller]
    Poller -->|Single DB Tx| PG[(PostgreSQL\nemails schema)]
    PG -->|Poll every 5s\nFOR UPDATE SKIP LOCKED| Outbox[OutboxPublisher]
    Outbox -->|Publisher Confirms| RMQ[(RabbitMQ\nQuorum Queue)]
    RMQ -->|Dead-letter after\n20 retries / bad JSON| DLQ[(Dead-Letter\nQuorum Queue)]
    RMQ -->|prefetchCount = 1\nmanual ack| Consumer[EmailMessagePersistedConsumer]
    Consumer -->|MediatR INotification| Handler[EmailMessagePersistedHandler]
    Handler -->|Generate summary| Ollama[Ollama Local LLM]
    Handler -->|Insert EmailReading| PG
    Client[HTTP Client / Swagger UI] -->|GET /api/email/*| API[EmailAndPdfReaderApi]
    API -->|MediatR Queries| PG
```

1. **Ingestion (`MailboxPoller`)**: Connects over SSL to the configured IMAP server every 5 minutes, fetches messages received since the last polling window, sanitizes subject, sender, and body text before storage (HTML bodies are sanitized with HtmlSanitizer, then converted to plain text via MimeKit), and stores each message plus an outbox record in a single PostgreSQL transaction.
2. **Reliable Event Relay (`OutboxPublisher`)**: Polls `emails."outbox"` every 5 seconds in batches of 50, publishes `EmailMessagePersisted` events to RabbitMQ with publisher confirmations, and marks each row as published.
3. **Asynchronous Summarization (`EmailMessagePersistedConsumer` -> `EmailMessagePersistedHandler`)**: Consumes events one at a time, dispatches them through MediatR, invokes the configured local Ollama model to summarize the email in its original language, and persists the result in `emails."emailReading"`.
4. **Query API (`EmailController`)**: Exposes read endpoints for mailboxes, stored emails, and generated summaries, backed by MediatR query handlers and OpenAPI / Swagger UI.

---

## Architectural Decisions

### 1. Clean Architecture & Strict Layering
The solution is split into `Domain`, `Application`, `Infrastructure`, `Api`, and `Migrations`:
- **`EmailAndPdfReaderDomain`** has zero external package or project dependencies and holds pure domain models (`Mailbox`, `EmailMessage`, `EmailReading`, `OutboxMessage`).
- **`EmailAndPdfReaderApplication`** depends only on `Domain` and `MediatR`. It defines repository, unit-of-work, messaging, and summarization abstractions along with query and event handlers.
- **`EmailAndPdfReaderInfrastructure`** implements all I/O concerns (MailKit, Dapper/Npgsql, RabbitMQ, OllamaSharp) and registers background services via `AddInfrastructure`.
- **`EmailAndPdfReaderApi`** is a thin composition root and HTTP boundary.

**Why:** Keeps business orchestration decoupled from specific brokers, mail providers, databases, or LLM runtimes (for example, swapping Ollama for another `IEmailSummarizer` requires no changes in `Application` or `Domain`).

### 2. Transactional Outbox Pattern
`MailboxPoller` writes the `emailMessage` row and the corresponding `outbox` row inside the same PostgreSQL transaction (`UnitOfWork`). A separate `OutboxPublisher` background service reads unpublished rows using:

```sql
SELECT "id", "emailMessageId", "createdAt", "publishedAt"
FROM emails."outbox"
WHERE "publishedAt" IS NULL
ORDER BY "createdAt"
LIMIT @Limit
FOR UPDATE SKIP LOCKED;
```

Supported by a partial index (`outboxUnpublishedCreatedAtIdx WHERE "publishedAt" IS NULL`).

**Why:** Eliminates dual-write failures between PostgreSQL and RabbitMQ. If RabbitMQ is temporarily down, emails are still safely persisted and automatically published once the broker recovers. `FOR UPDATE SKIP LOCKED` also makes the sweep safe if multiple instances run concurrently.

### 3. At-Least-Once Delivery with End-to-End Idempotency
`OutboxPublisher` publishes to RabbitMQ (waiting for broker publisher confirmations) *before* updating `publishedAt`. If the database update or commit fails after a broker ack, the event will be published again. Every downstream stage is designed to tolerate duplicates:
- **Email ingestion:** `UNIQUE ("mailboxId", "externalId")` with `ON CONFLICT DO NOTHING`; an outbox row is only inserted when `InsertAsync` actually inserted a new row.
- **Email summarization:** `EmailMessagePersistedHandler` checks for an existing `EmailReading` before calling Ollama, and `emails."emailReading"` enforces `UNIQUE ("emailMessageId")` with `ON CONFLICT DO NOTHING`.

**Why:** Guarantees no emails are silently lost while preventing duplicate records or redundant LLM calls under retries.

### 4. RabbitMQ Quorum Queues, Dead-Lettering, and Single-Source Topology
- **Centralized declarations (`RabbitMqTopology`)**: Both the publisher and consumer declare queues through a single shared helper so queue arguments never drift (which would cause RabbitMQ to close the channel).
- **Quorum queues (`x-queue-type = quorum`)**: Both the main queue and dead-letter queue are durable quorum queues. Quorum queues enforce a default delivery limit (20 attempts) before routing poison messages to the dead-letter queue, avoiding infinite requeue loops.
- **Selective nacking (`EmailMessagePersistedConsumer`)**: Unreadable/empty JSON payloads are immediately nacked with `requeue: false` (straight to the DLQ). Transient handler failures (e.g., Ollama unavailable) are nacked with `requeue: true` so they retry up to the quorum delivery limit.
- **Backpressure & connection reuse**: The consumer sets `prefetchCount: 1` with manual acknowledgements so slow LLM summarization does not overload memory. A single `RabbitMqConnection` singleton is shared and retained across transient disconnects so `RabbitMQ.Client` automatic recovery can restore it.

### 5. SQL-First Data Access (Dapper + Unit of Work + DbUp)
- **Dapper + explicit `UnitOfWork`**: Queries and writes use explicit parameterized SQL via Dapper over `NpgsqlConnection`, coordinated through `IUnitOfWorkFactory` / `UnitOfWork` when multi-statement atomicity is required.
- **Standalone DbUp Migrations (`EmailAndPdfReaderMigrations`)**: Schema changes are versioned as embedded SQL scripts (`001_...`, `002_...`, `003_...`) executed by a dedicated console runner using `DbUp` rather than EF Core migrations or automatic startup migrations.

**Why:** Gives full control over PostgreSQL-specific features (such as `ON CONFLICT DO NOTHING`, `FOR UPDATE SKIP LOCKED`, and partial indexes) and keeps schema deployment explicit and separate from API startup.

### 6. CQRS & In-Process Dispatch with MediatR
- Read operations in `EmailController` are modeled as `IQuery<TResponse>` / `IQueryHandler<TQuery, TResponse>` via MediatR.
- Consumed RabbitMQ messages are deserialized into `EmailMessagePersisted : INotification` and published into a fresh DI scope (`IServiceScopeFactory.CreateAsyncScope()`) per delivery.

**Why:** Keeps controllers thin and decouples the RabbitMQ transport consumer from the application-level summarization workflow.

### 7. Local LLM Summarization & Payload Bounds
- **Ollama (`OllamaSharp`)**: Summaries are generated locally via Ollama with `Stream = false` and a prompt instructing the model to summarize in the same language as the email.
- **Body truncation**: `EmailMessageMapper` caps stored `BodyText` at 32,000 characters, and `OllamaEmailSummarizer` caps the prompt body at 8,000 characters.

**Why:** Keeps email content private on local hardware, avoids unbounded database rows, and keeps prompts within small local model context windows (e.g., `qwen2.5:1.5b`).

### 8. Graceful Degradation When Unconfigured
`MailboxPoller`, `OutboxPublisher`, and `EmailMessagePersistedConsumer` validate their respective options (`MailboxCheckOptions`, `RabbitMqOptions`) before running. If credentials or settings are omitted, the worker logs a warning naming the required environment variables and skips execution instead of crashing the API host.

---

## Tech Stack

| Category | Technology |
| --- | --- |
| Runtime & Web API | .NET 10 (`net10.0`), ASP.NET Core, `Microsoft.AspNetCore.OpenApi`, `NSwag.AspNetCore` |
| Application / Mediator | `MediatR` 12.5 |
| Database & Migrations | PostgreSQL 18 (`postgres:18-alpine`), `Npgsql`, `Dapper`, `DbUp` (`dbup-postgresql`) |
| Email Ingestion | `MailKit` 5.0, `MimeKit.Core` 5.0 |
| Messaging | RabbitMQ 4.4.1 (`rabbitmq:4.4.1-management`), `RabbitMQ.Client` 7.3 |
| AI Summarization | Ollama (`OllamaSharp` 5.5) |
| Local Infrastructure | Docker Compose |

---

## Project Structure

```text
EmailAndPdfReader/
├── compose.yml                                  # PostgreSQL 18 + RabbitMQ 4.4.1 services
├── .env                                         # Local environment variables (do not commit secrets)
├── .vscode/
│   ├── launch.json                              # HTTPS debug profile loading .env
│   └── tasks.json                               # PowerShell build and migrate tasks
└── backend/
    ├── EmailAndPdfReader.slnx                   # .NET solution file
    └── src/
        ├── EmailAndPdfReaderDomain/             # Entities: Mailbox, EmailMessage, EmailReading, OutboxMessage
        ├── EmailAndPdfReaderApplication/        # Abstractions, MediatR queries & EmailMessagePersistedHandler
        ├── EmailAndPdfReaderInfrastructure/     # Dapper repositories, UnitOfWork, MailKit poller, RabbitMQ, Ollama
        ├── EmailAndPdfReaderApi/                # ASP.NET Core host, OpenAPI/Swagger, EmailController, PdfController
        └── EmailAndPdfReaderMigrations/         # DbUp runner & embedded SQL scripts (001–003)
```

---

## Database Schema

All tables live in the `emails` schema (created by `backend/src/EmailAndPdfReaderMigrations/Scripts/`):

- **`emails."mailbox"`**: Tracks monitored mailbox addresses (`id`, `address` unique, `lastReadAt`).
- **`emails."emailMessage"`**: Stores ingested emails (`id`, `mailboxId`, `externalId`, `subject`, `fromAddress`, `fromName`, `receivedAt`, `bodyText`), uniquely constrained on `("mailboxId", "externalId")`.
- **`emails."emailReading"`**: Stores AI-generated summaries (`id`, `emailMessageId` unique, `summary`, `modelName`, `readAt`).
- **`emails."outbox"`**: Transactional outbox table (`id`, `emailMessageId`, `createdAt`, `publishedAt`) with partial index `outboxUnpublishedCreatedAtIdx` on `("createdAt") WHERE "publishedAt" IS NULL`.

---

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker & Docker Compose](https://docs.docker.com/get-docker/)
- [Ollama](https://ollama.com/) running locally (for email summarization)
- An IMAP-enabled mailbox (e.g., Gmail with an App Password)

### 1. Configure Environment Variables

Create a `.env` file in the repository root with your local values:

```env
Environment=Development

# PostgreSQL (Docker Compose + .NET ConnectionStrings:Default)
POSTGRES_DB=email_pdf_reader_db
POSTGRES_USER=app_user
POSTGRES_PASSWORD=change_me
ConnectionStrings__Default=Host=localhost;Port=5436;Database=email_pdf_reader_db;Username=app_user;Password=change_me

# IMAP Mailbox Poller
Mailbox__Host=imap.gmail.com
Mailbox__Port=993
Mailbox__Username=your-email@example.com
Mailbox__Password=your-imap-app-password

# RabbitMQ
RabbitMq__Host=localhost
RabbitMq__Port=5672
RabbitMq__Username=emailreader
RabbitMq__Password=change_me
RabbitMq__Queue=email-message-persisted
RabbitMq__DeadLetterQueue=email-message-persisted-dead

# Ollama
Ollama__Uri=http://127.0.0.1:11434
Ollama__Model=qwen2.5:1.5b
```

> **Note:** RabbitMQ applies `RABBITMQ_DEFAULT_USER` and `RABBITMQ_DEFAULT_PASS` only on first initialization of an empty `rabbitmq_data` volume. If you change those credentials later, recreate the volume (`docker compose down -v`) or update the user via RabbitMQ Management UI.

### 2. Start Infrastructure (PostgreSQL & RabbitMQ)

```bash
docker compose up -d
```

- **PostgreSQL**: `127.0.0.1:5436`
- **RabbitMQ AMQP**: `127.0.0.1:5672`
- **RabbitMQ Management UI**: `http://127.0.0.1:15672`

### 3. Set Up Ollama

Ensure Ollama is running on `http://127.0.0.1:11434` and pull the configured model:

```bash
ollama pull qwen2.5:1.5b
```

### 4. Run Database Migrations

Using the VS Code task: run the **`migrate`** task from `.vscode/tasks.json`.

Or via PowerShell from the repository root:

```powershell
Get-Content .env | Where-Object { $_ -match '^\s*[^#][^=]*=' } | ForEach-Object {
    $parts = $_ -split '=', 2
    [Environment]::SetEnvironmentVariable($parts[0].Trim(), $parts[1].Trim().Trim('"').Trim("'"), 'Process')
}
dotnet run --project backend/src/EmailAndPdfReaderMigrations/EmailAndPdfReaderMigrations.csproj
```

### 5. Run the API

Using VS Code: launch **`Debug EmailAndPdfReaderApi (HTTPS)`** (loads `.env` automatically).

Or via PowerShell (with `.env` loaded into the session as shown above):

```powershell
dotnet run --project backend/src/EmailAndPdfReaderApi/EmailAndPdfReaderApi.csproj --launch-profile https
```

- **API (HTTPS)**: `https://localhost:7197`
- **API (HTTP)**: `http://localhost:5021`
- **OpenAPI Spec (Development)**: `https://localhost:7197/openapi/v1.json`
- **Swagger UI (Development)**: `https://localhost:7197/swagger`

---

## API Reference

### Email Endpoints (`/api/email`)

| Method | Route | Description |
| --- | --- | --- |
| `GET` | `/api/email/mailboxes` | Returns all tracked mailboxes ordered by address. |
| `GET` | `/api/email/emailMessages` | Returns all persisted emails (including `bodyText`) ordered by `receivedAt` descending. |
| `GET` | `/api/email/emailReadings` | Returns all generated email summaries ordered by `readAt` descending. |
| `GET` | `/api/email/emailReadings/{emailMessageId}` | Returns the summary for a specific email message GUID, or `404 Not Found`. |

### PDF Endpoints (`/api/pdf`)

- `PdfController` is currently a scaffolded placeholder; PDF ingestion and reading features are not yet implemented.

---

## Known Limitations & Roadmap

- **Pagination:** `GET /api/email/emailMessages` and `GET /api/email/emailReadings` currently return all rows without pagination or limits.
- **Polling Watermark Persistence:** `MailboxPoller` initializes its `_deliveredAfter` watermark to `DateTimeOffset.UtcNow` in memory on startup; `emails."mailbox"."lastReadAt"` is not yet read or updated across restarts, so emails arriving while the service is stopped are not backfilled.
- **Batch Ingestion Optimization:** `MailboxPoller` currently fetches MIME bodies one message at a time and inserts one row per SQL command; for high-volume mailboxes, batching IMAP fetches and multi-row inserts is planned.
- **PDF Reader Pipeline:** PDF upload/extraction and summarization (`PdfController`) are still to be implemented.
- **Automated Tests:** No unit or integration test project is included yet.
