[CmdletBinding(SupportsShouldProcess, ConfirmImpact='Medium')]
param(
    [Parameter(Mandatory)]
    [ValidateScript({ $_.Scheme -eq 'https' -or ($_.Scheme -eq 'http' -and $_.IsLoopback) }, ErrorMessage = 'BaseUri must use HTTPS.')]
    [uri]$BaseUri,
    [Parameter(Mandatory)][string]$ApiKey,
    [ValidateRange(1, [long]::MaxValue)][long[]]$AssetIds,
    [ValidateRange(1, [long]::MaxValue)][long]$UserId,
    [ValidateRange(1, [long]::MaxValue)][long[]]$AgentIds
)
$ErrorActionPreference = 'Stop'
if ($AssetIds -and -not $PSBoundParameters.ContainsKey('UserId')) {
    throw 'UserId is required when reassigning assets.'
}
$root = $BaseUri.AbsoluteUri.TrimEnd('/')
$headers = @{ Authorization = 'Basic ' + [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("${ApiKey}:X")) }
foreach ($assetId in $AssetIds) {
    if ($PSCmdlet.ShouldProcess("Asset $assetId", "Assign to requester $UserId")) {
        Invoke-RestMethod -Method Put -Uri "$root/assets/$assetId" -Headers $headers -ContentType 'application/json' -Body (@{user_id=$UserId} | ConvertTo-Json)
    }
}
foreach ($agentId in $AgentIds) {
    if ($PSCmdlet.ShouldProcess("Agent $agentId", "Deactivate agent")) {
        Invoke-RestMethod -Method Delete -Uri "$root/agents/$agentId" -Headers $headers
    }
}
