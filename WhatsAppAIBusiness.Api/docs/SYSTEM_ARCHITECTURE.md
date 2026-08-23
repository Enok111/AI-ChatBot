# System Architecture

```mermaid
flowchart LR
  UI[React + TypeScript] -->|Axios + JWT| API[ASP.NET Core 8 API]
  API -->|EF Core| DB[(SQL Server)]
  WA[WhatsApp customer] --> META[Meta Cloud API]
  META -->|Webhook| API
  API -->|Reply| META
  API -->|Final fallback| GEM[Gemini]
```

The JWT contains role and tenant identity. `SuperAdminOnly` and `TenantOnly` policies protect controllers. Tenant services derive tenant scope from the authenticated user. The anonymous webhook instead resolves the tenant from WhatsApp metadata/`PhoneNumberId` and saved `WhatsAppSettings`.

Reply priority:

1. Menu greeting, number, title, or keyword
2. Active conversation context
3. Industry flow and tenant customization
4. Business Profile
5. AI Training answers
6. Gemini fallback
7. Friendly fallback/staff handoff

```mermaid
sequenceDiagram
  participant C as Customer
  participant M as Meta
  participant A as API
  participant D as SQL Server
  C->>M: Message
  M->>A: POST webhook
  A->>D: Resolve tenant and save inbound
  A->>D: Read menu/state/profile/training
  A->>M: Send generated reply
  A->>D: Save outbound
  M-->>C: Reply
```

Development Swagger is enabled only in Development. Current CORS allows any origin; restrict it for production. Protect or remove `/api/debug/config`.
