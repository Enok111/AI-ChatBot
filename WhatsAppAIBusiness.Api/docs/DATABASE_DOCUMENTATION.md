# Database Documentation

SQL Server stores identity, configuration, training, state, and live messages. Tenant-owned tables use `TenantId`; unique indexes enforce one setting/profile per tenant and unique menu/state keys.

| Table | Purpose |
|---|---|
| Roles, Users, Tenants | identity, role, business account |
| BusinessKnowledgeQuestions/Answers | reusable questions and tenant answers |
| AISettings, TestChatMessages | reply policy and test history |
| TenantBusinessProfiles | detailed tenant facts |
| TenantMenuOptions | numbered direct replies |
| CustomerConversationStates | phone/session, intent, step, flow key, JSON data, completion/expiry |
| ActionHandoffs, TenantBookingHandoffSettings | staff/action/booking links |
| WhatsAppSettings | PhoneNumberId, WABA ID, token, verify token, connection state |
| WhatsAppCustomers/Conversations/Messages | live customer and inbound/outbound log |
| IndustryFlowTemplates/Steps | reusable industry workflows |
| TenantFlowCustomizations | tenant flow overrides |
| BusinessTypeQuestionTemplates | business-specific training templates |

```mermaid
erDiagram
  ROLES ||--o{ USERS : assigns
  USERS ||--o| TENANTS : owns
  TENANTS ||--o{ BUSINESS_KNOWLEDGE_ANSWERS : has
  BUSINESS_KNOWLEDGE_QUESTIONS ||--o{ BUSINESS_KNOWLEDGE_ANSWERS : answers
  TENANTS ||--o| TENANT_BUSINESS_PROFILES : has
  TENANTS ||--o{ TENANT_MENU_OPTIONS : has
  TENANTS ||--o{ CUSTOMER_CONVERSATION_STATES : tracks
  TENANTS ||--o| WHATSAPP_SETTINGS : connects
  TENANTS ||--o{ WHATSAPP_CUSTOMERS : serves
  WHATSAPP_CUSTOMERS ||--o{ WHATSAPP_CONVERSATIONS : starts
  WHATSAPP_CONVERSATIONS ||--o{ WHATSAPP_MESSAGES : contains
  INDUSTRY_FLOW_TEMPLATES ||--o{ INDUSTRY_FLOW_STEPS : contains
```

For a new database, review and run numbered `SQL/` scripts in order. Back up before upgrades. Coordinate manual scripts with `DatabaseSchemaInitializer`, which runs at API startup.
