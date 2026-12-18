# Knowledge articles

## Onboarding and routing

Configure Workflow Automator to POST event ID, ticket ID, category, and subcategory to /api/webhook with the shared secret header X-Webhook-Secret. Configure the three onboarding group IDs and category/subcategory routes. Verify the task list in Freshservice. Reuse the same event ID for retries.

## Access reconciliation

Export the authoritative roster with email, active, and groups columns; use semicolons between group IDs. POST to /api/access/preview with the roster as a JSON string. Review flagged changes, then submit the same roster and approval token to /api/access/apply. Check the audit table after application.

## Reports and CAB

Open the reporting screen, select the report and applicable group, and export CSV or Excel. In CAB, choose the week start and export Markdown or Word. Investigate freeze conflicts before approving a change.

## Bulk administration

Follow [PowerShell administration](admin-script.md) to preview asset assignment and agent deactivation before applying them.
