# Change record

## Identification

| Field | Value |
|---|---|
| Change ID | CHG-HUB-001 |
| Change type | Normal |
| Service | Service desk process automation |
| Requester | Service desk supervisor |
| Implementation owner | Process automation team lead |
| Risk classification | Moderate |
| Planned window | To be agreed with service owner outside the configured filing-season freeze |
| Status | Submitted for review |

## Description and business justification

Introduce the Freshservice Automation Hub to standardize onboarding task assignment, category routing, access maintenance, operational reporting, and weekly CAB preparation. The release includes a versioned EF Core schema, SQL Server reporting objects, application service APIs, a Blazor interface, nightly synchronization, and PowerShell administrative operations. This gives analysts a repeatable process during peak demand while preserving approval and audit evidence.

The scope includes the application host, database, Freshservice integration account, Workflow Automator webhook, and associated operational documentation. Review the [requirements](requirements.md) and [MVP brief](mvp-brief.md) before accepting the change.

## Risk and impact assessment

| Risk | Impact | Control |
|---|---|---|
| Incorrect group routing | Delayed access or equipment fulfillment | Validate configured group IDs and confirm a representative request for each route. |
| Incorrect roster grants or removals | Excessive privilege or loss of required support access | Require a roster owner, review the diff, and bind approval to the current plan. Export the prior membership for recovery. |
| Schema or application startup failure | Unavailable reports and synchronization | Back up the database, retain the previous release package, and verify migrations before opening the site. |
| API throttling or interrupted webhook processing | Delayed or incomplete fulfillment | Honor Retry-After, retain stable event identities, and compare partial task completion before replay. |
| Changes during filing season | Increased taxpayer service disruption | Verify the maintenance window and record CAB approval for any exception. |

The expected interruption is limited to the application activation and validation window. Notify service desk staff and the service owner before the change begins and when service is restored.

## Test evidence

| Evidence | Acceptance linkage |
|---|---|
| Release build and xUnit checks | R01 through R10 |
| bUnit table and CAB checks | R08 through R10 |
| SQLite service flow and SQL Server integration checks | R03, R04, R09 |
| Measured webhook and roster scenarios, report requests | [Results](results.md) |
| PowerShell preview and execution | [Administration verification](admin-script.md) |
| Startup, shutdown, and publication steps | [Deployment runbook](iis-deployment.md) |

Attach the test run output, release revision, database backup identifier, and operator acceptance record to the change ticket before authorization.

## Implementation plan

1. Confirm change approval, maintenance window, staffing, and notification recipients.
2. Record the current configuration, group mappings, and integration settings. Save the current release package and back up the database. Export current agent memberships.
3. Disable webhook delivery at the source during the change. Stop the application pool.
4. Publish the approved revision, apply schema migrations, verify database objects, and configure protected credentials and connection settings.
5. Start the application. Confirm health, synchronization, report and CAB views, and export compatibility. Review access preview using an approved sample roster.
6. Enable webhook delivery. Submit an authorized example onboarding event and confirm routed tasks and duplicate suppression.
7. Notify the service desk and update the change ticket with evidence and actual completion time.

## Backout plan

Initiate backout if the application fails health checks, migrations fail, routing is incorrect, or authorized access is changed unexpectedly. Disable the webhook at the source, stop the application, restore the prior release package and compatible database backup, and restore its configuration. Reconcile external ticket, task, and agent writes separately using the prior roster and audit records. Restoring a local database does not reverse upstream operations.

Restart the prior release, confirm user access and operational reports, and notify affected staff. Record the failure and corrective actions before rescheduling.

## CAB decision

| Approval field | Entry |
|---|---|
| Service owner approval | Pending |
| Security and access owner approval | Pending |
| Technical peer review | Pending |
| CAB decision and conditions | Pending |
| Approved implementation and backout windows | Pending |
| Implementation and validation completed by | Pending |
| Post-implementation review and closure | Pending |
