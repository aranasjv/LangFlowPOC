# Langflow Automation Portal (Next.js + FSD)

This frontend is a reusable portal for Langflow-integrated automation operations.

## Run

```bash
cd frontend/langflow-automation-portal
npm install
cp .env.local.example .env.local
npm run dev
```

By default it uses:

- `NEXT_PUBLIC_AUTOMATION_API_BASE_URL=http://localhost:8000`

## FSD Layout

- `src/app` - Next.js routes and root layout.
- `src/pages` - route-level page composition.
- `src/widgets` - larger dashboard-level UI blocks.
- `src/features` - user actions (load flows, create flow, clone template, trigger job).
- `src/entities` - flow entity types and API methods.
- `src/shared` - API client, config, and primitive UI components.
