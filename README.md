# Result Notification System App

This repository contains the Result Notification System Razor Pages application (ASP.NET Core, .NET 9).

Prerequisites
- .NET 9 SDK
- Visual Studio Community 2026 (recommended) or VS Code
- Git (or GitHub CLI `gh`)

Getting started (local)

1. Restore and build:
   - dotnet restore
   - dotnet build

2. Run locally:
   - dotnet run --project ./
   - Or open the solution in Visual Studio and press F5.

Security / secrets
- Do not commit sensitive files (appsettings.Development.json, user secrets). Use the ASP.NET Core Secret Manager or environment variables for credentials.

How to push the project to GitHub (example, run from project root)

Using Git (HTTPS):

   git init
   git add .
   git commit -m "Initial commit"
   git branch -M main
   git remote add origin https://github.com/USERNAME/REPO.git
   git push -u origin main

Using GitHub CLI (if installed and authenticated):

   gh repo create REPO --public --source=. --remote=origin --push

Notes
- Replace placeholders (USERNAME/REPO) with your values.
- If the remote repository is not empty, pull and resolve conflicts before pushing.

Development notes
- Target framework: .NET 9
- Project type: Razor Pages

Contributing
- Open an issue or create a PR.

License
- Add a LICENSE file if you want to specify licensing.

If you want, I can add a basic GitHub Actions workflow for CI or create a LICENSE file.
