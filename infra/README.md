# Azure Infrastructure (Free-Tier Bicep)

Provisions all HQMP Azure resources using free or free-grant tiers and passwordless Managed Identity authentication.

## Resources & Tiers

| Component | Azure Resource | Tier / Plan | Free Allowance / Notes |
| --- | --- | --- | --- |
| API (`HQMP.Api`) | App Service (`app,linux`, `.NET 10`) | `F1` Free | 60 CPU min/day, 1 GB RAM, `alwaysOn: false` |
| Worker (`HQMP.Functions`) | Function App (`dotnet-isolated`, `10.0`) | `FC1` Flex Consumption | 250k executions + 100k GB-s free/month (`Y1` Linux does not support `.NET 10`) |
| Frontend (`web`) | Azure Static Web Apps | `Free` | 100 GB bandwidth/month; calls API via `VITE_API_BASE_URL` + CORS |
| Database | Azure SQL Serverless | `GP_S_Gen5_2` (`useFreeLimit: true`) | 100k vCore-sec + 32 GB storage free/month (1 per subscription), `AutoPause` on limit |
| Storage | StorageV2 (`Standard_LRS`) | Pay-as-you-go | Minimal pennies for low volume (no `$0` Storage SKU in Azure); shared keys disabled |
| Observability | Log Analytics + App Insights | `PerGB2018` | 5 GB/month free grant; capped at `0.1 GB/day` |

## One-Time GitHub OIDC Setup

Both [infra.yml](../.github/workflows/infra.yml) and [cd.yml](../.github/workflows/cd.yml) authenticate via GitHub OIDC (`azure/login@v2`) with zero long-lived Azure publish profiles or storage keys.

1. Create an Entra App Registration / Service Principal (or User-Assigned Managed Identity) and add a **Federated Credential** for your GitHub repo (`master` branch and `pull_request` / environment `prod`).
2. Grant that identity **Contributor** and **User Access Administrator** (needed for RBAC role assignments in `rbac.bicep`) on the target subscription or resource group.
3. Add these **GitHub Repository Secrets**:
   - `AZURE_CLIENT_ID`
   - `AZURE_TENANT_ID`
   - `AZURE_SUBSCRIPTION_ID`
4. Add these **GitHub Repository Variables**:
   - `AZURE_RESOURCE_GROUP` (e.g. `rg-hqmp-prod`)
   - `AZURE_LOCATION` (optional, default `westus2`)
   - `AZURE_SWA_LOCATION` (optional, default `westus2`; must be `westus2`, `centralus`, `eastus2`, `westeurope`, or `eastasia`)
   - `VITE_ENTRA_CLIENT_ID`, `VITE_ENTRA_TENANT_ID`, `ENTRA_ADMIN_GROUP_ID` (optional, for Entra ID API/UI auth)

## Manual Local Validation / Deployment

```powershell
az bicep build --file infra/main.bicep

az deployment group create `
  --resource-group rg-hqmp-prod `
  --template-file infra/main.bicep `
  --parameters infra/main.bicepparam `
  --parameters sqlEntraAdminObjectId="<your-object-id>" sqlEntraAdminLogin="<your-upn>" sqlEntraAdminPrincipalType="User"
```
