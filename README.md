# Hybrid Question Matching Platform

Production-oriented portfolio platform for extracting, retrieving, ranking, reviewing, and evaluating questions across a repository.

## Stack

- React 19 + Vite + Material UI
- ASP.NET Core 10 clean solution
- SQLite locally or Azure SQL, with Dapper
- Structured Serilog logging
- Swagger/OpenAPI
- Azure-ready service boundaries

## Run locally

```powershell
dotnet run --project HQMP.Api
```

Open Swagger at `https://localhost:xxxx/swagger` using the HTTPS endpoint printed by the API.

```powershell
cd web
npm install
npm run dev
```

The Vite development server proxies `/api` to `http://localhost:5079`. Change the proxy if your API uses another port.

## Core flow

PDF upload -> matching job -> extracted questions -> normalized retrieval -> exact/fuzzy/semantic strategies -> configurable ensemble -> confidence category -> decision record -> human-review queue.

## API

- `GET /api/v1/health`
- `GET/POST /api/v1/questions`
- `POST /api/v1/jobs`
- `GET /api/v1/jobs/{id}`
- `GET /api/v1/review`
- `POST /api/v1/review/{id}`
- `GET/POST /api/v1/evaluation`
- `GET /api/v1/analytics`

## Architecture decisions

See `docs/adr/`.

## Cloud deployment

The local implementation provides replaceable abstractions for retrieval, semantic scoring, normalization, storage, and matching. Azure Blob, Queue, Functions, Application Insights, Pinecone, and Entra ID integrations are represented in configuration and architecture boundaries and can be substituted through dependency injection.
