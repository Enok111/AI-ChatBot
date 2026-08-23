# Local Running Guide

Requirements: .NET 8 SDK, SQL Server/LocalDB, Node.js/npm, and optionally ngrok, Meta, and Gemini.

Configure `ConnectionStrings:DefaultConnection`, JWT key/issuer/audience, Gemini key/model, and WhatsApp verify token using placeholders. Use User Secrets:

```powershell
dotnet user-secrets set "Jwt:Key" "YOUR_LONG_RANDOM_KEY"
dotnet user-secrets set "Gemini:ApiKey" "YOUR_GEMINI_API_KEY"
```

Run reviewed numbered `SQL/` scripts in order or use the startup initializer according to your environment policy.

Backend:

```powershell
dotnet restore
dotnet build
dotnet run
```

Development URLs: `http://localhost:5191`, `https://localhost:7065`; Swagger is `/swagger`.

Frontend, from sibling `WhastAppAIBusiness.UI`:

```powershell
npm install
npm run build
npm run dev
```

Set the UI API base URL and allowed CORS origin. For local WhatsApp:

```powershell
ngrok http 5191
```

Use `https://YOUR_NGROK_URL/api/whatsapp/webhook`. Start SQL → API → UI → create/configure tenant → Test Chat → ngrok/Meta.
