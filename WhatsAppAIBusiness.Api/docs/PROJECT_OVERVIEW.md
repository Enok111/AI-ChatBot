# WhatsApp AI Business Assistant Platform

This multi-tenant platform lets businesses configure a WhatsApp AI assistant without changing code. It serves platform administrators, business owners, staff, and WhatsApp customers. Supported types are Retail, Salon, Restaurant, Hotel, Tuition, Playzone, Healthcare, and Custom; the current demo is a retail/mobile shop.

Main capabilities include JWT login for SuperAdmin and Tenant roles, tenant management, business setup/profile, AI Training, numbered menus, industry conversation flows, staff/booking handoff, AI Test Chat, WhatsApp Cloud API integration, message logs, and a dashboard setup checklist.

```mermaid
flowchart TD
  A[SuperAdmin] --> B[Creates tenant]
  B --> C[Tenant setup]
  C --> D[Profile, training, menus and flows]
  D --> E[AI Test Chat]
  E --> F[WhatsApp Cloud API]
  F --> G[Live customer chat]
  G --> H[Message logs]
```

Repository layout: the API is `WhatsAppAIBusiness.Api`, the sibling UI is `WhastAppAIBusiness.UI`, database scripts are under `SQL/`, and these guides are under `docs/`.
