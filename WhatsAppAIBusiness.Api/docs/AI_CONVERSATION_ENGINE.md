# AI Conversation Engine

Controlled business content is preferred over generative output. Test Chat and live WhatsApp use the same tenant-scoped reply service.

Priority: Menu Options → active state → industry flow/customization → Business Profile → AI Training → Gemini → friendly/staff fallback.

`CustomerConversationStates` is unique by tenant and phone/session. It stores `CurrentIntent`, `CurrentStep`, `CurrentFlowKey`, `CollectedDataJson`, last messages, `IsCompleted`, and `ExpiresAt`. Test Chat uses a synthetic key such as `AI_TEST_CHAT_{tenantId}`; WhatsApp uses the real customer phone.

| Industry | Typical flow |
|---|---|
| Retail | product/model → storage/color → stock/price → delivery/pickup → warranty/repair/staff |
| Salon | service → date/time → price/staff |
| Restaurant | items → delivery/pickup → location |
| Hotel | room → check-in/nights/guests → price/location |
| Tuition | subject/grade → schedule → fees/contact |
| Playzone | package → date/time → children/location |
| Healthcare | service/appointment → time/contact; no diagnosis |
| Custom | requirement → clarification → summary/handoff |

Example:

```text
Customer: Hi
Bot: 1 Services 2 Prices 3 Opening Hours 4 Location 5 Contact Staff
Customer: 1
Bot: What product are you looking for?
Customer: iPhone 14, 128GB, pink
Bot: Do you need delivery or pickup?
```

Gemini is called only after controlled sources cannot answer. Rate limits, invalid keys, and timeouts must fall back safely. It must not invent stock, price, policy, or medical diagnosis.
