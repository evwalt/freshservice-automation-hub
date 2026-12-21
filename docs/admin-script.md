# PowerShell administration

## Purpose and ownership

The administration script supports bulk equipment reassignment and agent deactivation through the Freshservice API v2. It is intended for authorized asset custodians and access administrators acting on an approved service request or change.

## Inputs

| Parameter | Meaning |
|---|---|
| BaseUri | Freshservice API v2 base URI. HTTPS is required except for a loopback address. |
| ApiKey | API key for the authorized integration account. Supply it through protected configuration. |
| AssetIds | One or more Freshservice asset display identifiers to reassign. |
| UserId | Destination requester identifier when reassigning assets. Required with AssetIds. |
| AgentIds | One or more agent identifiers to deactivate. |
| WhatIf | Preview each target and proposed operation before sending mutation requests. |

The script assigns assets using PUT and deactivates agents using the Freshservice DELETE agent endpoint. PowerShell ShouldProcess supplies the preview and confirmation behavior.

## Procedure

1. Obtain the approved transfer or deactivation list. Export current asset assignments and affected agent details for recovery.
2. Run the preview. The following example uses the local fixture server and its demonstration credential.

```powershell
pwsh
./scripts/Invoke-FreshserviceAdmin.ps1 -BaseUri http://localhost:5081/api/v2 -ApiKey demo -AssetIds 301 -UserId 501 -AgentIds 402 -WhatIf
```

3. Review the listed targets and operations against the approved request. Confirm that the requester and agent identifiers are distinct and correct for their intended records.
4. After approval, execute the same command without -WhatIf.

```powershell
./scripts/Invoke-FreshserviceAdmin.ps1 -BaseUri http://localhost:5081/api/v2 -ApiKey demo -AssetIds 301 -UserId 501 -AgentIds 402
```

5. Verify the asset assignment and agent status in Freshservice. Record the affected identifiers, operation, operator, approval reference, and time in the originating request.

## Troubleshooting and recovery

A permission failure requires review of the integration account and rights. A missing record requires checking the identifier against Freshservice. The script stops when an API request fails, so examine the resulting state of earlier targets before proceeding with the remaining operations.

When reversal is authorized, the custodian can reassign equipment to its previous requester. The access owner can restore agent status and required group membership according to the approved identity record.

## Verification

Verified December 18, 2026 against the local API fixture: preview left asset 301 assigned to requester 401; approved execution assigned it to requester 501 and set agent 402 inactive. Both mutation requests returned success. Compare these fields before and after each subsequent verification.
