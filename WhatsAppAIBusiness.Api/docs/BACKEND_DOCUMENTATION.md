# Backend Documentation

The .NET 8 API uses ASP.NET Core controllers, EF Core SQL Server, JWT Bearer authentication, BCrypt, Swagger, typed `HttpClient`, and dependency injection.

| Area | Purpose |
|---|---|
| `Program.cs` | DI, EF, JWT policies, CORS, Swagger, middleware, startup schema initialization |
| `Controllers/` | HTTP routes and authorization |
| `Services/` + `Interfaces/` | business, AI, conversation, Gemini, WhatsApp logic |
| `Models/` | EF entities |
| `DTOs/` | request/response contracts |
| `Data/AppDbContext.cs` | constraints, indexes, relationships |
| `Helpers/` | JWT and current-user/tenant access |
| `SQL/` | ordered database scripts |

| Module | Main implementation | Main data |
|---|---|---|
| Authentication | `AuthController`, `AuthService`, `JwtHelper` | Roles, Users, Tenants |
| Tenants | `TenantsController`, `TenantService` | Users, Tenants |
| Setup/profile | setup/profile controllers | Tenants, TenantBusinessProfiles |
| Training | knowledge/tenant-answer controllers | questions, answers |
| Menus/flows | menu and industry-flow services/controllers | menu, templates, steps, customizations, state |
| Handoff | action and booking controllers/services | ActionHandoffs, booking settings |
| Test chat | `TestChatController`, reply service | TestChatMessages, state |
| WhatsApp | settings/webhook/messages controllers, cloud/processor services | settings, customers, conversations, messages |
| Dashboard | `DashboardController` | aggregated tenant configuration |

Expected configuration:

```json
{
  "ConnectionStrings":{"DefaultConnection":"YOUR_SQL_CONNECTION"},
  "Jwt":{"Key":"YOUR_LONG_RANDOM_KEY","Issuer":"YOUR_ISSUER","Audience":"YOUR_AUDIENCE"},
  "Gemini":{"ApiKey":"YOUR_GEMINI_API_KEY","Model":"YOUR_MODEL"},
  "WhatsApp":{"VerifyToken":"YOUR_VERIFY_TOKEN"}
}
```

Use User Secrets locally and a managed secret store in production.
