# JobHunter - Project Context & Rules

## Overview
Open-source, industry-agnostic, AI-powered job hunting and CV matching dashboard built with **.NET 8**, **Blazor (MudBlazor)**, **SQLite**, **Dapper**, and **Google Gemini AI**.

## Architecture Reference
For detailed database schemas, data flows, and design decisions, read `docs/architecture.md`.

## Core Rules
- **Industry-Agnostic:** NEVER hardcode profession or tech terms (e.g., `.NET`, `C#`, `developer`) in search helpers, URLs, or logic. Derive all keywords dynamically from the user's profile (`SearchTerms`).
- **UI Language:** All user-facing strings (headings, buttons, labels, placeholders, empty states, snackbars) MUST be strictly in English.
- **Data Access:** Use **Dapper + SQLite** through repository classes. Do NOT introduce EF Core or write SQL directly inside Razor components.
- **Fresh Search & Persistence:** Keep unhandled search results in memory (`_activeJobs`). Persist ONLY `Applied` and `Skipped` listings to SQLite, and filter them out from future searches.
- **Bulk Performance:** Always wrap bulk SQLite inserts (such as the UK Visa Sponsors CSV sync) in a single transaction.
- **Secrets & Files:** Read `GEMINI_API_KEY` from environment variables only. Never commit API keys, `*.db`, `*.sqlite`, or personal CV files.

## Verification
- After making code changes, always run `dotnet build` to ensure zero compilation errors.
- Preserve existing `IJobCollector` implementations and the LinkedIn Post bulk import flow.

## Design Principles & Patterns
- **Single Responsibility (SRP):** Keep Razor components focused strictly on UI state and user interaction. Move business logic, CSV parsing, and matching rules into dedicated services (`Services/`).
- **Repository Pattern:** All SQLite/Dapper queries must live in `Repositories/`. Never write SQL in Razor pages or services.
- **Dependency Inversion (DIP):** Depend on interfaces (`IJobCollector`, `IUkSponsorRepository`, etc.) injected via DI rather than instantiating concrete classes.
- **Open/Closed (OCP):** Add new job boards by implementing `IJobCollector` without modifying existing search orchestration logic.
- **No Over-Engineering:** Avoid introducing unnecessary abstractions (e.g., CQRS, MediatR, EF Core) for this local-first SQLite app.