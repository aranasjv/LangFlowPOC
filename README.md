# Langflow Automation Framework Base (.NET 10)

This repository now includes a reusable foundation for team automation on top of Langflow, not only a review bot.

It supports:

- Langflow flow lifecycle operations (list, create, clone-from-template)
- scheduled automation job triggering (Hangfire)
- GitLab webhook ingestion and async processing
- Power Automate integration for downstream team workflows
- a new Next.js frontend scaffold with FSD architecture for future automation modules

## Flow

1. GitLab project webhook calls `POST /api/webhooks/gitlab`.
2. The ASP.NET Core service validates `X-Gitlab-Token` and queues the push event.
3. A background worker fetches commit diffs from the GitLab REST API.
4. The service builds a constrained review prompt and calls Langflow `POST /api/v1/run/{flowId}`.
5. Langflow returns a concise review with verdict, risk, findings, and suggested tests.
6. The service posts a JSON payload to a Power Automate HTTP trigger.
7. Power Automate posts the review into Teams.

## Project Layout

- `src/Langflow.Automation.Domain`: domain entities and shared result models
- `src/Langflow.Automation.Application`: use cases and abstraction interfaces
- `src/Langflow.Automation.Infrastructure`: external gateway implementation (Langflow API)
- `src/LangflowGitLabReview.Api`: ASP.NET Core host (HTTP API, webhook endpoints, Hangfire, static dashboard)
- `frontend/langflow-automation-portal`: Next.js (App Router) frontend with FSD layering
- `langflow/FLOW_SETUP.md`: how to create the Langflow flow used by this PoC
- `power-automate/request-schema.json`: schema for the Power Automate Parse JSON step
- `power-automate/review-card.template.json`: sample Adaptive Card payload for Teams
- `samples/gitlab-push-event.json`: sample webhook payload for local testing
- `scripts/send-sample-webhook.ps1`: helper script to post the sample payload locally

## Configuration

Copy `.env.example` to `.env` when using Docker Compose, or map the same variables into your ASP.NET Core host environment.

Required settings:

- `GitLab__BaseUrl`
- `GitLab__PrivateToken`
- `GitLab__WebhookSecret`
- `Langflow__BaseUrl`
- `Langflow__FlowId`
- `PowerAutomate__FlowUrl`

Optional but useful:

- `Langflow__ApiKey` if your Langflow instance requires API auth
- `Langflow__GlobalVariables__OPENAI_API_KEY` if your Langflow model uses OpenAI credentials from headers
- `PowerAutomate__BearerToken` or `PowerAutomate__HeaderName` plus `PowerAutomate__HeaderValue` if your flow endpoint is fronted by additional auth
- `Review__MaxCommitsPerPush`, `Review__MaxDiffFiles`, `Review__MaxDiffCharacters` to control prompt size
- `Hangfire__DailyCron` to control the daily recurring schedule (`0 9 * * *` means 9:00 daily)
- `Hangfire__TimeZoneId` to control schedule timezone (example: `Asia/Manila`)

## Run Locally

Build:

```powershell
$env:DOTNET_CLI_HOME='C:\GitHub\AI\LangFlowPOC\.dotnet'
dotnet build src\LangflowGitLabReview.Api\LangflowGitLabReview.Api.csproj
```

Run:

```powershell
$env:DOTNET_CLI_HOME='C:\GitHub\AI\LangFlowPOC\.dotnet'
dotnet run --project src\LangflowGitLabReview.Api\LangflowGitLabReview.Api.csproj
```

Health endpoint:

```text
GET http://localhost:5139/api/health
```

Hangfire dashboard:

```text
GET http://localhost:5139/hangfire
```

The exact local port depends on your ASP.NET Core launch profile unless you set `ASPNETCORE_URLS` or run through Docker.

### Automation API Surface

New base endpoints:

- `GET /api/automation/flows`
- `POST /api/automation/flows`
- `POST /api/automation/flows/clone`
- `POST /api/automation/jobs/daily/run-now`

Legacy dashboard routes are still available for compatibility (`/api/langflow/*`).

### Run Next.js Portal

```powershell
cd frontend\langflow-automation-portal
npm install
Copy-Item .env.local.example .env.local
npm run dev
```

Portal URL (default): `http://localhost:3000/dashboard`

## Run With Docker

```powershell
Copy-Item .env.example .env
docker compose up --build
```

This starts:

- Langflow on `http://localhost:7860`
- The review service on `http://localhost:8000`
- Hangfire dashboard on `http://localhost:8000/hangfire`

## GitLab Setup

1. In your GitLab project, add a webhook pointing to `https://your-host/api/webhooks/gitlab`.
2. Set the secret token to the same value as `GitLab__WebhookSecret`.
3. Enable push events.
4. Use a GitLab personal access token or project access token in `GitLab__PrivateToken` with access to repository diffs.

## Langflow Setup

Use the instructions in [langflow/FLOW_SETUP.md](/C:/GitHub/AI/LangFlowPOC/langflow/FLOW_SETUP.md). The PoC expects a simple flow that accepts one text input and returns one text response.

## Power Automate Setup

1. Create an automated cloud flow using the `When an HTTP request is received` trigger.
2. Add a `Parse JSON` action and paste the schema from [power-automate/request-schema.json](/C:/GitHub/AI/LangFlowPOC/power-automate/request-schema.json).
3. Add a Teams action such as `Post adaptive card in a chat or channel`.
4. Use the sample card in [power-automate/review-card.template.json](/C:/GitHub/AI/LangFlowPOC/power-automate/review-card.template.json).
5. Copy the trigger URL into `PowerAutomate__FlowUrl`.

## Test The Webhook

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\send-sample-webhook.ps1 -BaseUrl http://localhost:8000 -Secret change-me
```

The script uses [samples/gitlab-push-event.json](/C:/GitHub/AI/LangFlowPOC/samples/gitlab-push-event.json) as the payload.

## Output Payload Shape

The service sends Power Automate a JSON body with:

- project metadata
- commit metadata
- review verdict and risk
- review summary
- bullet findings
- suggested tests
- raw markdown review body

That means you can either post a simple text message to Teams or render a richer Adaptive Card.

## Notes

- This PoC intentionally handles push events only.
- Review jobs currently run in-process for PoC speed. For production scale, replace the queue with durable storage/broker.
- If your GitLab or Langflow instance uses internal certificates, set `GitLab__VerifySsl=false` or `Langflow__VerifySsl=false` only in trusted internal environments.
- If Langflow says connections were removed as invalid after cloning a template, that template is usually not a fully compatible graph for your current component set/version. Use a known-good internal template flow as the source for cloning when possible.
