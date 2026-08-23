# User Flow

## Business owner

1. SuperAdmin creates tenant and login.
2. Tenant signs in and completes Business Setup.
3. Tenant completes Business Profile.
4. Tenant answers AI Training questions.
5. Tenant configures Menu Options.
6. Tenant customizes industry conversation flows.
7. Tenant configures Action/Booking Handoff.
8. Tenant validates behavior in AI Test Chat.
9. Tenant saves WhatsApp Cloud API settings.
10. Customer messages the connected number.
11. The assistant replies and stores incoming/outgoing logs.

## Customer

```mermaid
flowchart TD
  A[Send Hi] --> B[See menu]
  B --> C[Choose number/title]
  C --> D[Answer follow-up]
  D --> E[State stores details]
  E --> F{Complete?}
  F -->|No| D
  F -->|Yes| G[Summary/answer]
  G --> H[Complete or staff handoff]
```

Customers may use `menu`, `back`, `cancel`, or `reset` to return to a known state. Configure and test the assistant before connecting a production WhatsApp number.
