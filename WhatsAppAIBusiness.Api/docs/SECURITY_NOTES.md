# Security Notes

- Never expose WhatsApp tokens, Gemini keys, JWT keys, or passwords.
- Use environment variables/User Secrets locally and a managed vault in production.
- Mask secrets in responses/UI; redact logs.
- Use HTTPS, strong BCrypt passwords, short JWT lifetimes, rotation, and rate limits.
- Enforce roles and derive tenant scope from trusted JWT claims.
- Filter every tenant-owned query by tenant.
- Encrypt sensitive fields/backups and restrict database/network access.
- Use a least-privilege permanent Meta system-user token.
- Validate input and Meta `X-Hub-Signature-256`.
- Define retention/deletion for phone numbers and message content.
- Healthcare flows must not diagnose.

Current hardening priorities:

1. Restrict public SuperAdmin bootstrap after installation.
2. Protect/remove `/api/debug/config`.
3. Replace `AllowAnyOrigin` CORS with an allowlist.
4. Remove sample/default verify tokens and rotate exposed values.
5. Add webhook signature validation, secret redaction, and audit logging.
6. Avoid plaintext long-lived tokens where possible.

Test that Tenant A cannot read/update/infer Tenant B profile, training, menus, flows, WhatsApp settings, customers, conversations, or messages.
