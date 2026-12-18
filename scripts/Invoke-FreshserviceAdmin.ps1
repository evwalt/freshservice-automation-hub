[CmdletBinding(SupportsShouldProcess, ConfirmImpact='Medium')]
param(
    [Parameter(Mandatory)][string]$BaseUri,
    [Parameter(Mandatory)][string]$ApiKey,
    [long[]]$AssetIds,
    [long]$UserId,
    [long[]]$AgentIds
)
$ErrorActionPreference = 'Stop'
$headers = @{ Authorization = 'Basic ' + [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("${ApiKey}:X")) }
foreach ($assetId in $AssetIds) {
    if ($PSCmdlet.ShouldProcess("Asset $assetId", "Assign to requester $UserId")) {
        Invoke-RestMethod -Method Put -Uri "$($BaseUri.TrimEnd('/'))/assets/$assetId" -Headers $headers -ContentType 'application/json' -Body (@{user_id=$UserId} | ConvertTo-Json)
    }
}
foreach ($agentId in $AgentIds) {
    if ($PSCmdlet.ShouldProcess("Agent $agentId", "Deactivate agent")) {
        Invoke-RestMethod -Method Delete -Uri "$($BaseUri.TrimEnd('/'))/agents/$agentId" -Headers $headers
    }
}
