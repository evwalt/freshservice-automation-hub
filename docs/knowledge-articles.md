# Knowledge articles

## Onboarding task automation

**Purpose:** Turn a new-hire service request into three fulfillment tasks owned by access, equipment, and accounts groups.

**Trigger:** Workflow Automator sends a request notification with the Onboarding subcategory. A stable event identifier is required for every delivery.

**Procedure**

1. Confirm the group IDs under the Onboarding configuration and the parent ticket in Freshservice.
2. Configure the Workflow Automator web request to send POST to the hub's /api/webhook route over HTTPS. Place the shared secret in the X-Webhook-Secret header.
3. Map the source event to the payload below. Preserve the event ID on every retry.

```json
{
  "eventId": "onboarding-101",
  "ticketId": 101,
  "category": "Service Request",
  "subcategory": "Onboarding"
}
```

4. Submit an authorized example event and verify that the three tasks appear under the parent ticket with the configured group assignments.
5. Confirm that replaying the event creates zero additional tasks.

**Troubleshooting:** A 401 indicates the header or configured secret needs correction. A 400 indicates missing or invalid event data. If task creation stops partway through the request, replay the same event. The hub matches the event ID in existing task descriptions and creates only the missing tasks. Investigate throttling, group permissions, and ticket availability. Maintain the existing event identity during retry.

## Category-based routing

**Purpose:** Assign incoming tickets to the service desk group responsible for their category and subcategory.

**Trigger:** A webhook event for a non-onboarding ticket whose fields match a configured route.

**Procedure**

1. Maintain the category, subcategory, and approved group ID under Routing in the application configuration. The example mapping routes Hardware / Laptop to group 20.
2. Send the event as described in the onboarding article, using the source ticket and correct category values.
3. Verify the assignment on the ticket. Confirm unusual or unmatched categories with the service desk supervisor.
4. Review routing rule changes under the normal change process and test a representative ticket for each changed rule.

**Troubleshooting:** An unchanged assignment may indicate an unmatched mapping or a completed duplicate event. Confirm the fields and event ID first. Check upstream access permissions if the assignment request fails.

## Agent access reconciliation

**Purpose:** Compare Freshservice agent privileges to an authoritative approved roster and record the actions applied.

**Trigger:** A scheduled access review or an approved joiner, mover, or leaver roster update.

**Procedure**

1. Obtain the current roster from its owner. Confirm its completeness because omitted agents are flagged as stale. An empty roster, or one that would deactivate more than half of the active agents, is rejected. Use the CSV header email,active,groups with semicolon-separated group IDs. For example:

```csv
email,active,groups
alex@example.test,true,10;30
sam@example.test,false,
```

2. Submit the CSV as the roster string in a JSON request to POST /api/access/preview, using the operator credentials.
3. Review each change, including stale agents, membership mismatches, and active-state changes. Compare proposed privileges against the roster's approval and preserve the returned approval token.
4. After approval, send the same roster plus the approvalToken in a JSON request to POST /api/access/apply. Confirm the applied count and review AccessAuditEntries.
5. Verify resulting agent membership and state in Freshservice.

**Troubleshooting:** A 400 response describes an invalid or incomplete roster. A conflict response means agent access or the roster changed after the preview. Preview again and obtain approval for the newly computed changes. An audit entry whose reason starts with Pending marks an interrupted change. Compare audit entries against current Freshservice state before generating a new plan.

## Incremental synchronization

**Purpose:** Keep the operational ticket, change, access, asset, and requester data available for reports and integrations.

**Trigger:** Application startup and the nightly worker schedule. An operator may request POST /api/sync for an immediate refresh.

**Procedure**

1. Confirm that the configured Freshservice endpoint and database are reachable.
2. Check the worker log after startup. Review SyncCheckpoints to confirm the incremental resource cutoffs advance following successful pulls.
3. Open the relevant report or service API and compare selected records to Freshservice.
4. If an immediate refresh is needed, request the synchronization endpoint and confirm completion before using updated reports.

**Troubleshooting:** Check the application logs for upstream HTTP and database failures. Verify protected credentials, API access, and the most recent checkpoint, then retry the refresh after correction.

## Operational reports

**Purpose:** Give supervisors and custodians consistent SLA, aging, first-response, change, and warranty data.

**Trigger:** Daily queue review, an asset lifecycle review, or a service owner request for metrics.

**Procedure**

1. Open the reporting screen and choose the operational report.
2. Select an assignment group where applicable. Confirm the applied filter in the report and identify the records requiring action.
3. Export CSV or Excel when sharing findings. Confirm the exported title, filter, and selected values.
4. Assign follow-up work in Freshservice to the relevant owners.

**Troubleshooting:** If records are absent, review the filter, the report definition, and the synchronization checkpoint. Compare a known ticket or asset through its service API.

## Weekly CAB preparation

**Purpose:** Present pending changes in the selected week, with their risk, impact, planned windows, rollback plan, approval, and freeze conflicts.

**Trigger:** Weekly CAB preparation or a request to review a specific maintenance week.

**Procedure**

1. Open /cab and select the review week in UTC.
2. Compare planned start and end times to the approved maintenance windows. Examine the freeze conflict flag and investigate any overlap with the configured filing-season freeze.
3. Ensure risk, impact, rollback, and approval details are complete in Freshservice before CAB.
4. Export Word or Markdown and attach the review pack to the meeting record. Record CAB decisions against the individual changes.

**Troubleshooting:** If a change is missing, verify its planned start falls within the selected seven-day period, that its status is Open, Planning, Awaiting Approval, or Pending Release, and that synchronization is current. For a disputed freeze flag, verify both configured boundaries and the stored change window.

## Bulk administration

**Purpose:** Reassign equipment and deactivate agents using a repeatable operation with an explicit preview.

**Trigger:** An authorized asset transfer or agent departure.

**Procedure:** Follow [PowerShell administration](admin-script.md) to preview the selected identifiers, obtain operator approval, execute, and verify the resulting Freshservice state.

**Troubleshooting:** Check identifier validity, integration permissions, and any upstream failure before repeating an operation. Compare the affected records to the original approved request.
