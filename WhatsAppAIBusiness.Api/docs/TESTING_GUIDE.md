# Testing Guide

- [ ] Swagger opens; role logins work
- [ ] Tenant create/list/status works
- [ ] Cross-tenant access is denied
- [ ] Setup/profile/training/menu/flow/handoff save and reload
- [ ] AI Test Chat stores both sides
- [ ] WhatsApp settings return masked secrets
- [ ] Webhook verify accepts only correct token
- [ ] Live inbound/outbound logs are tenant-scoped
- [ ] Expired JWT is 401; wrong role is 403

Retail test sequences:

```text
Hi
1
iPhone 14 128GB pink delivery Jaffna
0771234567
```

```text
menu
1
Samsung charger
Samsung A15 fast charger
pickup
```

Also test `menu / 3 / today`, `menu / 4 / directions`, and `menu / 5 / stock check / 0771234567`.

For live WhatsApp, send `Hi`, test options 1–5 by number/title, complete a flow, and verify direction, tenant, customer, text, and timestamps in logs. Test unknown input and Gemini failure.

Add automated tests for authorization, tenant filtering, webhook idempotency/signature validation, reply priority, state expiry, and downstream failures.
