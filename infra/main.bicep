targetScope = 'resourceGroup'

@description('Primary Azure region for API, Functions, SQL, Storage, and Monitoring.')
param location string = resourceGroup().location

@description('Azure Static Web Apps region (Free tier is available in westus2, centralus, eastus2, westeurope, eastasia).')
@allowed([
  'westus2'
  'centralus'
  'eastus2'
  'westeurope'
  'eastasia'
])
param staticWebAppLocation string = 'westus2'

@description('Environment name used in resource naming.')
@allowed([
  'dev'
  'prod'
])
param environment string = 'prod'

@description('Short workload name.')
@minLength(2)
@maxLength(10)
param workloadName string = 'hqmp'

@description('Object ID (principalId) of the Microsoft Entra admin (user, group, or CI service principal) for Azure SQL.')
param sqlEntraAdminObjectId string

@description('Display name or UPN of the Microsoft Entra admin for Azure SQL.')
param sqlEntraAdminLogin string

@description('Principal type of the Azure SQL Entra admin.')
@allowed([
  'User'
  'Group'
  'Application'
])
param sqlEntraAdminPrincipalType string = 'Application'

@description('Optional Entra ID tenant ID for API JWT validation.')
param entraTenantId string = ''

@description('Optional Entra ID client ID for API JWT validation.')
param entraClientId string = ''

@description('Optional Entra ID Admin group object ID.')
param adminGroupId string = ''

var suffix = uniqueString(resourceGroup().id, environment)
var namePrefix = '${workloadName}-${environment}'
var cleanWorkload = toLower(replace(workloadName, '-', ''))
var storageAccountName = take('st${cleanWorkload}${environment}${suffix}', 24)
var sqlServerName = 'sql-${namePrefix}-${take(suffix, 6)}'
var apiAppName = 'app-${namePrefix}-api-${take(suffix, 6)}'
var functionAppName = 'func-${namePrefix}-${take(suffix, 6)}'
var staticWebAppName = 'swa-${namePrefix}-${take(suffix, 6)}'

module monitoring 'modules/monitoring.bicep' = {
  name: 'monitoring'
  params: {
    location: location
    namePrefix: namePrefix
  }
}

module storage 'modules/storage.bicep' = {
  name: 'storage'
  params: {
    location: location
    storageAccountName: storageAccountName
  }
}

module sql 'modules/sql.bicep' = {
  name: 'sql'
  params: {
    location: location
    sqlServerName: sqlServerName
    entraAdminObjectId: sqlEntraAdminObjectId
    entraAdminLogin: sqlEntraAdminLogin
    entraAdminPrincipalType: sqlEntraAdminPrincipalType
  }
}

module compute 'modules/compute.bicep' = {
  name: 'compute'
  params: {
    location: location
    staticWebAppLocation: staticWebAppLocation
    namePrefix: namePrefix
    apiAppName: apiAppName
    functionAppName: functionAppName
    staticWebAppName: staticWebAppName
    blobServiceUri: storage.outputs.blobEndpoint
    queueServiceUri: storage.outputs.queueEndpoint
    deploymentContainerUri: storage.outputs.deploymentContainerUri
    sqlServerFqdn: sql.outputs.sqlServerFqdn
    sqlDatabaseName: sql.outputs.databaseName
    appInsightsConnectionString: monitoring.outputs.appInsightsConnectionString
    entraTenantId: entraTenantId
    entraClientId: entraClientId
    adminGroupId: adminGroupId
  }
}

module rbac 'modules/rbac.bicep' = {
  name: 'rbac'
  params: {
    storageAccountId: storage.outputs.storageAccountId
    storageAccountName: storage.outputs.storageAccountName
    apiPrincipalId: compute.outputs.apiPrincipalId
    functionPrincipalId: compute.outputs.functionPrincipalId
  }
}

output apiAppName string = compute.outputs.apiAppName
output apiAppUrl string = compute.outputs.apiAppUrl
output functionAppName string = compute.outputs.functionAppName
output staticWebAppName string = compute.outputs.staticWebAppName
output staticWebAppUrl string = compute.outputs.staticWebAppUrl
output sqlServerFqdn string = sql.outputs.sqlServerFqdn
output sqlDatabaseName string = sql.outputs.databaseName
output storageAccountName string = storage.outputs.storageAccountName
