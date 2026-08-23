# Frontend Documentation

The sibling `WhastAppAIBusiness.UI` uses React, TypeScript, Vite, Tailwind CSS, Axios, and React Router.

| Location | Purpose |
|---|---|
| `src/api` | Axios client and API wrappers |
| `src/components` / `components/ui` | protected routing, navigation, status, alerts, reusable UI |
| `src/pages` | admin and tenant screens |
| `src/routes/AppRoutes.tsx` | public and role-protected routes |
| `src/layouts` | auth/dashboard shells |
| `src/types` | API types |
| `src/utils` | auth storage and role redirect |

There are currently no separate `context/` or `hooks/` folders.

| Page | Main API |
|---|---|
| Login | `POST /api/Auth/login` |
| Admin/Create Tenant | `/api/Tenants` |
| Tenant Dashboard | `/api/dashboard/setup-status` plus feature reads |
| Business Setup/Profile | `/api/tenant/business-setup`, `/api/business-profile` |
| AI Training | `/api/business-knowledge/*`, `/api/tenant-answers/generate-draft` |
| Menu Options | `/api/menu-options` |
| Conversation Training | `/api/industry-flows`, `/api/tenant-flow-customizations` |
| AI Test Chat | `/api/test-chat/*` |
| WhatsApp Settings/Logs | `/api/whatsapp-settings/*`, `/api/whatsapp/messages` |

The Axios interceptor attaches the Bearer token. `ProtectedRoute` enforces the stored role.

## Current contract mismatches

No logic was changed, but repository review found:

- UI uses `/api/action-handoff` GET/PUT; API exposes `/api/action-handoffs` GET/POST and `/api/booking-handoff`.
- UI calls `/api/whatsapp-settings/test-connection`; no matching controller action exists.
- UI calls `/api/tenant/ai-menu-options`; no matching controller action exists.

Align these contracts in a separate code change before relying on those actions.
