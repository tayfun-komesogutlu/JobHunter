# JobHunter

JobHunter is an open-source, industry-agnostic, AI-powered job hunting and CV matching dashboard built with **.NET 8**, **Blazor (MudBlazor)**, **SQLite**, **Dapper**, and **Google Gemini AI**.

It parses your PDF CV locally, aggregates remote and regional job listings from public APIs, helps you import LinkedIn posts without scraping, checks UK Visa Sponsor eligibility, and scores every opportunity against your profile.

## Features
- **Industry-Agnostic Search:** Works for any profession or sector. Dynamically builds clean, short-keyword search queries directly from your profile's search terms with zero hardcoded role assumptions.
- **Local PDF CV Parsing:** Extracts skills and experience from your PDF resume using `PdfPig`.
- **Automated Job Collectors:** Routes searches automatically based on selected location across Remotive, Jobicy, RemoteOK, Himalayas, and Arbeitnow.
- **Smart Fresh Results & Status Tracking:** Unhandled search results stay in memory so your feed always stays fresh. Only **Applied** and **Skipped** listings are persisted to SQLite, automatically filtering out previously handled jobs on future searches. Switch effortlessly between **Search Results**, **Applied**, and **Skipped** views.
- **UK Licensed Visa Sponsors:** Includes a dedicated **UK Visa Sponsors** page backed by SQLite with server-side paging, company/city/route filtering, and one-click sync from the official GOV.UK Register of Licensed Sponsors CSV. Matching job cards on the Dashboard automatically display a **`UK Licensed Sponsor`** badge.
- **External Search Shortcuts:** Generates clean, short-keyword links for LinkedIn Jobs/Posts, Kariyer.net, Techcareer.net, and Indeed.
- **LinkedIn Post Bulk Import:** Paste raw LinkedIn posts and let Gemini convert them into scored job cards (up to 20 cards per batch).
- **Match Scoring:** Ranks opportunities by `MatchScore` descending with uniform cards.

## Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- A free **Google Gemini API Key** from [Google AI Studio](https://aistudio.google.com/)

## Getting Started

1. **Clone the repository**
   ```bash
   git clone [https://github.com/](https://github.com/)<your-username>/JobHunter.git
   cd JobHunter


Configure your Gemini API Key
Set the GEMINI_API_KEY environment variable:

Windows (PowerShell):

PowerShell
$env:GEMINI_API_KEY="YOUR_API_KEY_HERE"
Linux / macOS:

Bash
export GEMINI_API_KEY="YOUR_API_KEY_HERE"
Run the application

Bash
dotnet run --project src/JobHunter.Web
Open the URL shown in the terminal (e.g. https://localhost:xxxx), create a profile, upload your PDF CV, and start searching.

Database
The app uses a local SQLite database (jobhunter.db) that is created automatically on first run. Database files are excluded from Git via .gitignore.