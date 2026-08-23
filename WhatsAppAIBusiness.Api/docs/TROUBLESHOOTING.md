# Troubleshooting

| Error | Cause | Fix |
|---|---|---|
| Message not received | webhook/subscription/tunnel/PhoneNumberId | Check `/ping`, logs, Meta status, `messages` subscription, tenant setting |
| 401 | expired/invalid JWT | Re-login; check key, issuer, audience, clock |
| 403 API | wrong role | Use correct role token |
| 403 webhook verify | token mismatch | Match Meta and saved/global verify token |
| `131030` | test recipient not allowed | Add recipient or use production number |
| ngrok changed | new free URL | Update Meta and tenant WebhookUrl |
| Access token error | expired/revoked/permissions | Rotate and verify permissions |
| Wrong Phone/WABA ID | copied wrong Meta value | Recopy from correct WhatsApp account |
| Gemini 429 | quota/rate limit | Back off, inspect quota/billing; use deterministic fallback |
| npm build | Node/dependency/type issue | Use supported Node, install, fix TypeScript output |
| dotnet build | SDK/package/running API | Use .NET 8, restore, stop process, rebuild |
| DB connection | server/string/permissions/TLS | Start SQL; verify database, login, connection string |
| CORS | wrong origin/API URL | Correct Axios URL and production allowlist |
| UI action 404 | route mismatch | Compare Swagger with frontend integration notes |

Diagnostic order: capture timestamp/status → browser/API logs → auth/role → tenant row → downstream response → minimal Swagger reproduction. Never share full secrets or customer data.
