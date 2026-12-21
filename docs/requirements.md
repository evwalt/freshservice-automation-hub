# Requirements and acceptance criteria

Use these identifiers in change records, test evidence, defect reports, and subsequent release reviews. Acceptance requires the stated behavior and evidence, with open defects assigned an owner and disposition by the service owner.

| ID | Requirement | Acceptance criteria | Verification |
|---|---|---|---|
| R01 | Authenticate to Freshservice API v2 and retrieve complete typed records. | The client sends Basic authentication using the API key as the username and X as the password, retrieves successive pages, and maps JSON responses to typed records. | ClientTests |
| R02 | Operate within API rate limits and report upstream failures. | A 429 response delays the retry according to Retry-After and succeeds when the upstream accepts it; a non-success response maps to FreshserviceException with its HTTP status. | ClientTests |
| R03 | Maintain a relational operational data store. | Migrations create dedicated resources, relationships, indexes, event identifiers, audit entries, and resource checkpoints. SQL Server reporting objects return expected data. | Database migration and SQL Server integration tests |
| R04 | Synchronize service desk records incrementally. | A successful initial pull stores current records. The next pull uses the persisted cutoff, safely replaces overlapping records, and advances its checkpoint. | Synchronization tests |
| R05 | Route onboarding work to responsible groups. | A valid onboarding event creates one task each for access, equipment, and accounts. A replay of its event identifier produces zero additional tasks, including after an interrupted request. | WorkflowTests; measure.sh |
| R06 | Authenticate incoming events and route categorized tickets. | Missing or incorrect shared secrets reject the request. A configured category and subcategory assign the ticket to the mapped group. Duplicate requests produce no additional work. | WorkflowTests and API verification |
| R07 | Reconcile agent access with an authoritative roster. | Preview identifies additions and removals of group membership, active-state changes, and stale agents. Empty and truncated rosters are rejected. Apply rejects an unmatched approval token before issuing writes. Completed changes produce audit records, and interrupted changes stay marked as pending. | AccessTests; measure.sh |
| R08 | Expose operational services through HTTP and Blazor. | Ticket, change, asset, access, and report operations are available under /api to authenticated operators. OpenAPI describes the HTTP surface. The worker and UI consume the application service layer. | WorkflowTests; API verification; ReportTests; CAB component tests |
| R09 | Provide accurate operational reports and exports. | SLA, aging, response, change calendar, and asset inventory reports display defined columns and appropriate filter context. CSV and Excel exports retain that context. | ReportTests; measure.sh; SQL Server integration tests |
| R10 | Prepare CAB review packs. | The selected week includes pending changes with risk, impact, planned start and end, rollback, approval status, and filing-season freeze flag. Freeze boundaries behave as defined and Word and Markdown exports contain the review data. | CabTests and CAB component tests |
| R11 | Support supervised bulk asset and agent administration. | PowerShell -WhatIf previews each operation without mutation. Approved execution changes asset assignments and deactivates specified agents. | [Administration verification](admin-script.md) |
| R12 | Deliver a diagnosable and reversible release. | IIS publication includes the application configuration. The implementation record specifies backup, smoke checks, rollback, and ownership. Local startup and shutdown are scriptable. | Publish profile, [deployment runbook](iis-deployment.md), dev_up.sh, dev_down.sh |

## Data acceptance

SQL Server integration verifies migrations, relational data, three reporting views, and the SLA stored procedure. It uses an isolated test database. SQLite exercises the local service flow with the same application services. The two provider paths must preserve the meaning of UTC timestamps, group membership, ticket status, and nullable deadlines.

## Operational acceptance

The service owner approves representative service requests and reports. Access owners compare proposed privileges to the source roster before approval. The change coordinator confirms the change pack and an accepted maintenance window. Record the release revision, verification commands, measured outcomes, and approval decision in the change record.
