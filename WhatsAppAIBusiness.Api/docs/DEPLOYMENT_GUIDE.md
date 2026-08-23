# Deployment Guide

Suggested topology: frontend on Vercel/Netlify/static hosting, API on Azure App Service/container/VPS, database on Azure SQL/managed SQL Server, and secrets in a vault.

Backend:

1. Provision SQL and a least-privilege login.
2. Back up and apply reviewed scripts/migrations.
3. Configure connection, JWT, Gemini, and WhatsApp secrets.
4. Run `dotnet publish -c Release`.
5. Set Production environment, HTTPS, monitoring, logs, and restart policy.
6. Restrict CORS, debug, and bootstrap endpoints.

Frontend: configure production API URL, run `npm ci` and `npm run build`, deploy `dist/`, configure SPA fallback, and allow only its origin in CORS.

Replace ngrok with `https://YOUR_API_DOMAIN/api/whatsapp/webhook`. Update Meta, verify callback, subscribe to `messages`, save correct PhoneNumberId/WABA ID, and use a permanent token.

Production checklist:

- [ ] Release builds/tests pass
- [ ] Database backed up/upgraded
- [ ] Secrets absent from repository/logs
- [ ] HTTPS/HSTS, restricted CORS, rate limiting
- [ ] Bootstrap/debug restricted; webhook signatures validated
- [ ] Tenant-isolation tests pass
- [ ] Stable webhook/permanent Meta token configured
- [ ] Live messages/logs tested
- [ ] Alerts, backups, retention, and rollback documented
