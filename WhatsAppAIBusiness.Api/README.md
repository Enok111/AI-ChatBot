# WhatsApp AI Business Assistant Platform

A multi-tenant platform for configurable WhatsApp business assistants using deterministic menus, industry flows, business knowledge, staff handoff, WhatsApp Cloud API, and Gemini fallback.

## Stack

- ASP.NET Core Web API .NET 8, EF Core, SQL Server, JWT
- React, TypeScript, Vite, Tailwind CSS, Axios, React Router
- Meta WhatsApp Cloud API and Gemini

## Structure

- `Controllers/`, `Services/`, `Models/`, `DTOs/`, `Data/`: backend
- `SQL/`: ordered database scripts
- `docs/`: complete documentation
- `../WhastAppAIBusiness.UI/`: sibling frontend

## Quick start

```powershell
dotnet restore
dotnet build
dotnet run
```

Frontend:

```powershell
npm install
npm run dev
```

See [Running Guide](docs/RUNNING_GUIDE.md).

## Documentation

- [Project Overview](docs/PROJECT_OVERVIEW.md)
- [System Architecture](docs/SYSTEM_ARCHITECTURE.md)
- [Access Flow](docs/ACCESS_FLOW.md)
- [User Flow](docs/USER_FLOW.md)
- [Backend](docs/BACKEND_DOCUMENTATION.md)
- [Frontend](docs/FRONTEND_DOCUMENTATION.md)
- [Database](docs/DATABASE_DOCUMENTATION.md)
- [API](docs/API_DOCUMENTATION.md)
- [WhatsApp Setup](docs/WHATSAPP_CLOUD_API_SETUP.md)
- [AI Conversation Engine](docs/AI_CONVERSATION_ENGINE.md)
- [Menu Options and Training](docs/MENU_OPTIONS_AND_TRAINING.md)
- [Business Profile](docs/BUSINESS_PROFILE_DOCUMENTATION.md)
- [Running Guide](docs/RUNNING_GUIDE.md)
- [Testing Guide](docs/TESTING_GUIDE.md)
- [Demo Script](docs/DEMO_SCRIPT.md)
- [Troubleshooting](docs/TROUBLESHOOTING.md)
- [Security](docs/SECURITY_NOTES.md)
- [Deployment](docs/DEPLOYMENT_GUIDE.md)

Demo: SuperAdmin login → create tenant → tenant setup/profile/training → menus/flows → AI Test Chat → WhatsApp Settings → live test → Message Logs.

> Never commit or share JWT keys, passwords, Gemini keys, WhatsApp tokens, or real verify tokens.
