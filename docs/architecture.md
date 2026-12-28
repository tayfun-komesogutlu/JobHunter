# JobHunter Architecture

## 1. High-Level Overview
JobHunter is a local-first web application designed to run with zero external database setup.

- **UI Layer:** Blazor Server + MudBlazor components (`Dashboard.razor`, `UkSponsors.razor`, etc.)
- **Data Access Layer:** Repository pattern using **Dapper** over **SQLite** (`jobhunter.db`)
- **AI Layer:** Google Gemini API (`GEMINI_API_KEY` env var) for CV matching and LinkedIn post parsing
- **Document Parsing:** `PdfPig` for local PDF CV extraction

## 2. Search & Status Persistence Flow
To prevent database bloat and keep job feeds fresh, unhandled search results are **not** stored in SQLite.

1. **Search / Import:**
    - Collectors (`IJobCollector`: Remotive, Jobicy, RemoteOK, Himalayas, Arbeitnow) or LinkedIn Post Bulk Import produce fresh listings.
    - `GetHandledUrlsAsync()` fetches URLs marked as `Applied` or `Skipped` from SQLite.
    - Matching handled URLs are excluded. Remaining listings are sorted by `MatchScore` descending and stored in memory (`_activeJobs`).
2. **User Actions:**
    - Clicking **Applied** or **Skipped** persists only that job record with its status to SQLite and removes it from `_activeJobs`.
3. **Dashboard Views:**
    - **Search Results (Default):** In-memory `_activeJobs`.
    - **Applied / Skipped:** Queried from SQLite via `GetByStatusAsync(status)`.

## 3. Industry-Agnostic Query Generation
All external search shortcuts avoid hardcoded role or technology names.

- `GetShortSearchKeyword()` extracts the first comma/semicolon-separated term from the active profile's `SearchTerms` and trims it to at most 2 words for reliable external matching.
- **Location Mapping:**
    - `Türkiye` is ordered first and `Worldwide` last in the location selector.
    - On LinkedIn Posts, `Türkiye` maps to `("Turkey" OR "Türkiye")` to capture both English and Turkish recruiter posts.
    - `Worldwide` maps to `hiring "{shortKw}" ("remote" OR "contract" OR "freelance" OR "B2B")`.

## 4. UK Visa Sponsors Module
Backended by the official **GOV.UK Register of Licensed Sponsors: Workers** CSV (~127,000+ rows).

### Table: `UkSponsors`
| Column | Type | Notes |
| --- | --- | --- |
| `Id` | `INTEGER PK` | Auto-increment |
| `OrganisationName` | `TEXT` | Original company name |
| `NormalizedName` | `TEXT` | Lowercased, stripped of punctuation & suffixes (`ltd`, `limited`, `plc`, `llp`, `inc`, `uk`, `co`, `corp`). Indexed. |
| `TownCity` | `TEXT` | Indexed for filtering |
| `County` | `TEXT` | |
| `TypeRating` | `TEXT` | e.g., Worker (A rating) |
| `Route` | `TEXT` | Indexed (e.g., Skilled Worker) |
| `LastUpdatedUtc` | `TEXT` | Sync timestamp |

### Performance Decisions
- **Server-Side Paging:** `UkSponsors.razor` uses `MudTable` with `ServerData` (`LIMIT / OFFSET`) so the browser never loads all 127,000+ rows at once.
- **Transactional Sync:** `UkSponsorSyncService` streams the GOV.UK CSV and inserts new records via `UpsertBatchAsync` inside a **single SQLite transaction** (completes in ~1–2 seconds).
- **Dashboard Badge Matching:** `GetNormalizedSponsorSetAsync()` loads normalized names into a `HashSet<string>` for instant $O(1)$ lookup and displays a `UK Licensed Sponsor` badge on matching job cards.

## 5. Configuration & Security
- `GEMINI_API_KEY` is read exclusively from environment variables (or prompted at runtime via `start.bat`).
- Local databases (`*.db`, `*.sqlite`) and user files are excluded via `.gitignore`.