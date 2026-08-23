# WhatsApp Cloud API Setup

Create a Meta Developer app, add WhatsApp, and connect a WhatsApp Business Account. Obtain `YOUR_PHONE_NUMBER_ID`, `YOUR_WABA_ID`, `YOUR_ACCESS_TOKEN`, and a private `YOUR_VERIFY_TOKEN`.

1. Start the API on port 5191.
2. Run `ngrok http 5191`.
3. Save the IDs/token/webhook in tenant WhatsApp Settings.
4. Configure Meta callback as `https://YOUR_NGROK_URL/api/whatsapp/webhook`.
5. Subscribe to the `messages` field.

Meta verifies with:

```text
/api/whatsapp/webhook?hub.mode=subscribe&hub.verify_token=YOUR_VERIFY_TOKEN&hub.challenge=12345
```

The API returns `12345` when tokens match. Meta POSTs message events to the same endpoint; the API resolves the tenant by phone-number metadata, logs inbound/outbound messages, and sends through Cloud API.

Meta test numbers only message approved recipients; error `131030` usually means the recipient is not allowed. Temporary tokens expire. Production should use a least-privilege permanent system-user token in a managed secret store.

Never share tokens. Use HTTPS, rotate exposed credentials, validate webhook signatures for production, and replace ngrok with a stable URL. A Cloud API number should not also be registered in the normal WhatsApp Business mobile app.
