@description('Azure region for Azure SQL.')
param location string

@description('Globally unique SQL server name.')
param sqlServerName string

@description('SQL database name.')
param databaseName string = 'hqmp'

@description('Microsoft Entra ID tenant ID.')
param entraTenantId string = subscription().tenantId

@description('Object ID (principalId) of the Microsoft Entra admin user, group, or service principal running schema provisioning.')
param entraAdminObjectId string

@description('Display name / UPN of the Microsoft Entra admin.')
param entraAdminLogin string

@description('Principal type of the Microsoft Entra admin.')
@allowed([
  'User'
  'Group'
  'Application'
])
param entraAdminPrincipalType string = 'Application'

resource sqlServer 'Microsoft.Sql/servers@2023-08-01' = {
  name: sqlServerName
  location: location
  properties: {
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
    administrators: {
      administratorType: 'ActiveDirectory'
      principalType: entraAdminPrincipalType
      login: entraAdminLogin
      sid: entraAdminObjectId
      tenantId: entraTenantId
      azureADOnlyAuthentication: true
    }
  }
}

// Allows Azure App Service and Functions (without paid VNet/Private Endpoints) to connect.
resource allowAzureServices 'Microsoft.Sql/servers/firewallRules@2023-08-01' = {
  parent: sqlServer
  name: 'AllowAllWindowsAzureIps'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

// Azure SQL Database Free Offer: 100,000 vCore-seconds and 32 GB storage free/month (1 per subscription).
// AutoPause stops compute billing when the free monthly limit is reached or after 60 minutes idle.
resource database 'Microsoft.Sql/servers/databases@2023-08-01' = {
  parent: sqlServer
  name: databaseName
  location: location
  sku: {
    name: 'GP_S_Gen5_2'
    tier: 'GeneralPurpose'
  }
  properties: {
    useFreeLimit: true
    freeLimitExhaustionBehavior: 'AutoPause'
    autoPauseDelay: 60
  }
}

output sqlServerFqdn string = sqlServer.properties.fullyQualifiedDomainName
output databaseName string = database.name
