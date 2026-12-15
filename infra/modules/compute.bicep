@description('Azure region for App Service and Functions.')
param location string

@description('Azure region for Static Web App (must be one of the supported SWA regions, e.g., westus2, centralus, eastus2, westeurope, eastasia).')
param staticWebAppLocation string

@description('Base resource prefix.')
param namePrefix string

@description('Globally unique API Web App name.')
param apiAppName string

@description('Globally unique Functions App name.')
param functionAppName string

@description('Static Web App name.')
param staticWebAppName string

@description('Storage account blob service URI.')
param blobServiceUri string

@description('Storage account queue service URI.')
param queueServiceUri string

@description('Blob container URI used for Flex Consumption deployment packages.')
param deploymentContainerUri string

@description('Blob container name for uploaded PDFs.')
param blobContainerName string = 'hqmp'

@description('SQL Server FQDN.')
param sqlServerFqdn string

@description('SQL Database name.')
param sqlDatabaseName string

@description('Application Insights connection string.')
param appInsightsConnectionString string

@description('Optional Entra ID tenant ID for API JWT validation.')
param entraTenantId string = ''

@description('Optional Entra ID application (client) ID for API JWT validation.')
param entraClientId string = ''

@description('Optional Entra ID Admin group object ID.')
param adminGroupId string = ''

var azureSqlConnection = 'Server=tcp:${sqlServerFqdn},1433;Database=${sqlDatabaseName};Encrypt=True;TrustServerCertificate=False;'

// Free (F1) Linux App Service Plan for the .NET 10 API.
resource apiPlan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: 'asp-${namePrefix}-api'
  location: location
  sku: {
    name: 'F1'
    tier: 'Free'
  }
  properties: {
    reserved: true
  }
}

resource staticWebApp 'Microsoft.Web/staticSites@2024-04-01' = {
  name: staticWebAppName
  location: staticWebAppLocation
  sku: {
    name: 'Free'
    tier: 'Free'
  }
  properties: {}
}

resource apiApp 'Microsoft.Web/sites@2024-04-01' = {
  name: apiAppName
  location: location
  kind: 'app,linux'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: apiPlan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0'
      alwaysOn: false
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
    }
  }
}

resource apiAppSettings 'Microsoft.Web/sites/config@2024-04-01' = {
  parent: apiApp
  name: 'appsettings'
  properties: {
    Database__AzureSqlConnection: azureSqlConnection
    Database__InitializeSchema: 'false'
    Database__SeedDemoData: 'false'
    Azure__BlobServiceUri: blobServiceUri
    Azure__QueueServiceUri: queueServiceUri
    Azure__BlobContainer: blobContainerName
    ApplicationInsights__ConnectionString: appInsightsConnectionString
    Cors__AllowedOrigins__0: 'https://${staticWebApp.properties.defaultHostname}'
    AzureAd__Instance: 'https://login.microsoftonline.com/'
    AzureAd__TenantId: entraTenantId
    AzureAd__ClientId: entraClientId
    AzureAd__Audience: empty(entraClientId) ? '' : 'api://${entraClientId}'
    Authorization__AdminGroupId: adminGroupId
  }
}

// Flex Consumption (FC1) plan: required for .NET 10 Isolated on Linux and includes a monthly free grant.
resource functionPlan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: 'asp-${namePrefix}-func'
  location: location
  sku: {
    name: 'FC1'
    tier: 'FlexConsumption'
  }
  properties: {
    reserved: true
  }
}

resource functionApp 'Microsoft.Web/sites@2024-04-01' = {
  name: functionAppName
  location: location
  kind: 'functionapp,linux'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: functionPlan.id
    httpsOnly: true
    siteConfig: {
      alwaysOn: false
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
    }
    functionAppConfig: {
      deployment: {
        storage: {
          type: 'blobContainer'
          value: deploymentContainerUri
          authentication: {
            type: 'SystemAssignedIdentity'
          }
        }
      }
      scaleAndConcurrency: {
        maximumInstanceCount: 40
        instanceMemoryMB: 2048
      }
      runtime: {
        name: 'dotnet-isolated'
        version: '10.0'
      }
    }
  }
}

resource functionAppSettings 'Microsoft.Web/sites/config@2024-04-01' = {
  parent: functionApp
  name: 'appsettings'
  properties: {
    AzureWebJobsStorage__credential: 'managedidentity'
    AzureWebJobsStorage__blobServiceUri: blobServiceUri
    AzureWebJobsStorage__queueServiceUri: queueServiceUri
    Database__AzureSqlConnection: azureSqlConnection
    Azure__BlobContainer: blobContainerName
    APPLICATIONINSIGHTS_CONNECTION_STRING: appInsightsConnectionString
  }
}

output apiAppName string = apiApp.name
output apiAppUrl string = 'https://${apiApp.properties.defaultHostname}'
output apiPrincipalId string = apiApp.identity.principalId

output functionAppName string = functionApp.name
output functionPrincipalId string = functionApp.identity.principalId

output staticWebAppName string = staticWebApp.name
output staticWebAppUrl string = 'https://${staticWebApp.properties.defaultHostname}'
