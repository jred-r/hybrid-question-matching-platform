# Hybrid Question Matching Platform

Production-oriented portfolio platform for extracting, retrieving, ranking, reviewing, and evaluating questions across a repository.

## Stack

- React 19 + Vite + Material UI
- ASP.NET Core 10 clean solution
- SQLite locally or Azure SQL, with Dapper
- Structured Serilog logging
- Built-in OpenAPI
- Azure-ready service boundaries

## Run locally

```powershell
dotnet run --project HQMP.Api
```

Open the OpenAPI document at `https://localhost:xxxx/openapi/v1.json` using the HTTPS endpoint printed by the API.

```powershell
cd web
npm install
npm run dev
```

The Vite development server proxies `/api` to `http://localhost:5157`, matching the API's HTTP launch profile.

## Core flow

PDF upload -> matching job -> extracted questions -> normalized retrieval -> exact/fuzzy/semantic strategies -> weighted ensemble -> confidence category -> decision record -> human-review queue.

## API

- `GET /api/v1/health`
- `GET/POST /api/v1/questions`
- `POST /api/v1/jobs`
- `GET /api/v1/jobs/{id}`
- `GET /api/v1/review`
- `POST /api/v1/review/{id}`
- `GET/POST /api/v1/evaluation`
- `GET /api/v1/analytics`

Document upload and job data require the configured Admin policy. Evaluation and experiment execution return `501 Not Implemented` until a labeled benchmark dataset and configurable weights are available; the API does not report placeholder metrics.

## Cloud deployment

The local implementation provides replaceable abstractions for retrieval, semantic scoring, normalization, storage, and matching. Azure Blob, Queue, Functions, Application Insights, and Entra ID integrations use managed identity where supported. The current matcher uses local token-based similarity; Pinecone retrieval and judge-based evaluation are not implemented.

Azure SQL, Blob Storage, and Queue Storage use managed identity / `DefaultAzureCredential`; no Azure storage key or SQL password is needed.

Configure these App Service settings:

- `Database__AzureSqlConnection`: `Server=tcp:<server>.database.windows.net,1433;Database=<database>;Encrypt=True;`
- `Azure__BlobServiceUri`: `https://<storage-account>.blob.core.windows.net`
- `Azure__QueueServiceUri`: `https://<storage-account>.queue.core.windows.net`
- `Azure__BlobContainer`: `hqmp`
- `Azure__ManagedIdentityClientId`: optional; only for a user-assigned managed identity

Enable the App Service system-assigned identity, or attach a user-assigned identity. Grant that identity the Azure SQL database roles it needs plus `Storage Blob Data Contributor` and `Storage Queue Data Contributor`. The app uses Azure SQL's `Active Directory Managed Identity` authentication mode. For local API development, leave `Database__AzureSqlConnection` empty and `Azure__BlobServiceUri`/`Azure__QueueServiceUri` empty; SQLite and local storage are used. `DefaultAzureCredential` can use Azure CLI or Visual Studio login locally.

Provision the Azure SQL schema once with an Entra administrator by running `HQMP.Infrastructure/Sql/schema-azure.sql`. Then grant the App Service identity data-only access in the target database:

```sql
CREATE USER [<app-service-identity-name>] FROM EXTERNAL PROVIDER;
ALTER ROLE db_datareader ADD MEMBER [<app-service-identity-name>];
ALTER ROLE db_datawriter ADD MEMBER [<app-service-identity-name>];
```

Set `Database__InitializeSchema=false` on App Service so the runtime identity does not need DDL permissions. The API initializes schema automatically for local development. The block that used to seed example questions is now an Infrastructure initializer; demo rows seed only in Development.

For the Functions host queue trigger, configure identity-based `AzureWebJobsStorage` settings using the Blob and Queue service URIs. `HQMP.Functions/local.settings.sample.json` shows local Azure CLI authentication; in Azure, use `AzureWebJobsStorage__credential=managedidentity` and grant the Function identity its queue/blob data roles. For a user-assigned Function identity, also set `AzureWebJobsStorage__clientId`. Do not copy credential strings into configuration.

The browser app uses MSAL with public Entra application and tenant IDs. It does not contain a client secret; managed identity is for the server-side Azure resource access, not browser sign-in.
