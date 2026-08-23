# API Documentation

Local base URL: `http://localhost:5191`. Protected calls require `Authorization: Bearer YOUR_JWT_TOKEN`.

| Group | Endpoints | Access |
|---|---|---|
| Auth | `POST /api/Auth/create-super-admin`, `POST /api/Auth/login` | Public/bootstrap |
| Tenants | `POST/GET /api/Tenants`, `GET /api/Tenants/{id}`, `PUT /api/Tenants/{id}/status` | SuperAdmin |
| Setup | `GET/PUT /api/tenant/business-setup` | Tenant |
| Profile | `GET/PUT /api/business-profile`, `POST .../reset-demo` | Tenant |
| Training | `GET .../questions`, `GET .../answers`, `POST .../answers`, `GET .../progress`, `POST /api/tenant-answers/generate-draft` | Tenant |
| Menus | `GET/PUT /api/menu-options`, `POST .../reset-default` | Tenant |
| Flows | `GET /api/industry-flows`, `GET .../all`, `GET/PUT /api/tenant-flow-customizations`, `POST .../reset-default` | Tenant |
| Handoff | `GET/POST /api/action-handoffs`, `GET/POST /api/booking-handoff` | Tenant |
| Chat | `POST /api/test-chat/ask`, `GET /api/test-chat/history` | Tenant |
| WhatsApp | `GET/POST /api/whatsapp-settings`, `POST .../send-test-message`, `GET .../messages` | Tenant |
| Logs | `GET /api/whatsapp/messages` | Tenant |
| Webhook | `GET .../ping`, `GET/POST /api/whatsapp/webhook` | Public |
| Dashboard | `GET /api/dashboard/setup-status` | Tenant |
| Demo/debug | `GET /api/demo/retail-suggestions`, `GET /api/debug/tenant-knowledge`, `GET /api/debug/config` | mixed |

## Examples

```http
POST /api/Auth/login
Content-Type: application/json

{"email":"tenant@example.com","password":"YOUR_PASSWORD"}
```

```json
{"token":"YOUR_JWT_TOKEN","role":"Tenant","userId":10,"tenantId":4}
```

```http
POST /api/Tenants
Authorization: Bearer YOUR_SUPERADMIN_JWT
Content-Type: application/json

{"businessName":"Demo Retail","email":"owner@example.com","password":"YOUR_PASSWORD","businessType":"Retail"}
```

```http
PUT /api/menu-options
Authorization: Bearer YOUR_TENANT_JWT
Content-Type: application/json

[{"optionNumber":1,"optionTitle":"Services","replyMessage":"Tell us what product you need.","isEnabled":true,"displayOrder":1}]
```

```http
POST /api/test-chat/ask
Authorization: Bearer YOUR_TENANT_JWT
Content-Type: application/json

{"message":"Hi"}
```

Webhook verification:

```text
/api/whatsapp/webhook?hub.mode=subscribe&hub.verify_token=YOUR_VERIFY_TOKEN&hub.challenge=12345
```

Success returns the challenge. Typical errors are `400` validation, `401` authentication, `403` role/token verification, `404` missing data, and `500` server/downstream failure. Use Development Swagger for exact current DTO schemas. Never expose real secrets.
