# Langflow Flow Setup

This PoC keeps Langflow intentionally simple.

The ASP.NET Core service already builds the full review prompt, so your Langflow flow only needs to:

1. accept one text input
2. send that text to your chosen chat model
3. return one text output

## Recommended Minimal Flow

1. Open Langflow.
2. Create a new flow from a blank flow or a basic prompting starter.
3. Add a text input component such as `Chat Input`.
4. Add one chat model component such as:
   - `OpenAI`
   - `Azure OpenAI`
   - `Anthropic`
   - any other model you already use in Langflow
5. Add a text output component such as `Chat Output`.
6. Connect `Chat Input -> Model -> Chat Output`.
7. Save the flow.
8. Copy the flow ID into `Langflow__FlowId`.

## Important Notes

- Do not hardcode the commit review prompt inside Langflow unless you want to. The API service sends the full prompt on each request.
- If Langflow itself is protected by an API key, set `Langflow__ApiKey`.
- If the model in Langflow expects credentials through Langflow global variables, set them with environment variables like:

```text
Langflow__GlobalVariables__OPENAI_API_KEY=sk-...
```

The service forwards those values as `X-LANGFLOW-GLOBAL-VAR-*` headers when it calls Langflow.

## Expected Response Format

The flow should return a plain text response that follows this structure:

```text
Verdict: APPROVE|WATCH|BLOCK
Risk: LOW|MEDIUM|HIGH
Summary:
...

Findings:
- ...

Tests:
- ...
```

The service parses that response and reshapes it into the Power Automate JSON payload.

