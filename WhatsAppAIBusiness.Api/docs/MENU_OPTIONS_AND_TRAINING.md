# Menu Options and Training

| Feature | Best use |
|---|---|
| Menu Options | fixed top-level choices and direct replies |
| AI Training | extra business Q&A |
| Conversation Training | stateful multi-step requirements |
| Business Profile | canonical hours, location, policy, contact facts |
| Gemini | unstructured final fallback |

```text
Customer: Hi
Bot:
1 Services
2 Prices
3 Opening Hours
4 Location
5 Contact Staff
Please reply with a number or option name.
```

Menu fields include number, title, emoji, keywords, reply, action type/link, enabled state, and display order. Menus run before Gemini because they are predictable, fast, inexpensive, tenant-editable, and resistant to hallucination.

Keep one clear fact per training answer. Include likely customer wording and local terms, but no secrets or private customer data. Test exact, paraphrased, misspelled, and unknown messages. Use an industry flow when several details must be collected.
