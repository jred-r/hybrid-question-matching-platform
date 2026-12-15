param(
    [Parameter(Mandatory = $true)]
    [string]$SqlServerFqdn,

    [Parameter(Mandatory = $true)]
    [string]$DatabaseName,

    [Parameter(Mandatory = $true)]
    [string]$ApiIdentityName,

    [Parameter(Mandatory = $true)]
    [string]$FunctionIdentityName,

    [string]$SchemaPath = (Join-Path $PSScriptRoot "..\..\HQMP.Infrastructure\Sql\schema-azure.sql")
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path $SchemaPath)) {
    throw "Schema script not found at '$SchemaPath'."
}

if (-not (Get-Module -ListAvailable -Name SqlServer)) {
    Install-Module -Name SqlServer -Force -Scope CurrentUser -AllowClobber
}
Import-Module SqlServer

$token = az account get-access-token --resource https://database.windows.net/ --query accessToken -o tsv
if ([string]::IsNullOrWhiteSpace($token)) {
    throw "Failed to acquire Entra access token for Azure SQL."
}

$schemaSql = Get-Content -Path $SchemaPath -Raw

Write-Host "Applying Azure SQL schema to $SqlServerFqdn/$DatabaseName..."
Invoke-Sqlcmd -ServerInstance $SqlServerFqdn -Database $DatabaseName -AccessToken $token -Query $schemaSql -QueryTimeout 120 -ErrorAction Stop

function Grant-ManagedIdentityRoles {
    param([string]$PrincipalName)

    $escapedLiteral = $PrincipalName.Replace("'", "''")
    $escapedIdent = $PrincipalName.Replace("]", "]]")

    $sql = @"
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'$escapedLiteral')
    CREATE USER [$escapedIdent] FROM EXTERNAL PROVIDER;
IF IS_ROLEMEMBER('db_datareader', '$escapedLiteral') <> 1
    ALTER ROLE db_datareader ADD MEMBER [$escapedIdent];
IF IS_ROLEMEMBER('db_datawriter', '$escapedLiteral') <> 1
    ALTER ROLE db_datawriter ADD MEMBER [$escapedIdent];
"@

    Write-Host "Ensuring db_datareader/db_datawriter roles for '$PrincipalName'..."
    Invoke-Sqlcmd -ServerInstance $SqlServerFqdn -Database $DatabaseName -AccessToken $token -Query $sql -QueryTimeout 60 -ErrorAction Stop
}

Grant-ManagedIdentityRoles -PrincipalName $ApiIdentityName
Grant-ManagedIdentityRoles -PrincipalName $FunctionIdentityName
Write-Host "Azure SQL schema and managed identity roles provisioned."
