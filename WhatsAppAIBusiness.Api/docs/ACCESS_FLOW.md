# Access Flow

| Role | Access |
|---|---|
| SuperAdmin | Login, create/list/read tenants, change tenant status |
| Tenant | Configure its own business, assistant, WhatsApp, test chat, and logs |

```mermaid
flowchart TD
  L[Login] --> R{JWT role}
  R -->|SuperAdmin| A[Admin dashboard]
  A --> C[Create/manage tenants]
  R -->|Tenant| T[Tenant dashboard]
  T --> S[Setup/profile]
  T --> K[Training/menu/flows]
  T --> W[WhatsApp/test/logs]
```

SuperAdmin uses `/admin/login`, receives a JWT from `POST /api/Auth/login`, and manages tenants through `/api/Tenants`. Tenant uses `/tenant/login`, then completes setup, profile, training, menus, handoff, testing, WhatsApp settings, and logs.

Missing/expired JWTs return `401`; wrong roles return `403`. Webhook GET/POST actions are public because Meta has no tenant JWT; verification token and WhatsApp routing data protect that boundary.

`POST /api/Auth/create-super-admin` is currently public. Use it only for controlled bootstrap, then restrict it before production.
