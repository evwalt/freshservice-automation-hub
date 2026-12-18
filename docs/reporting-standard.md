# Reporting standard

## Purpose and audience

Operational reports support analysts, service desk supervisors, asset custodians, and change coordinators. Every report uses the same application service for the browser and downloaded exports so that the selected data and column definitions have a common source.

## Presentation

- Use a descriptive page title, table caption, and row count. Associate every input with a visible label.
- Use semantic table markup, column heading scope, and keyboard-accessible controls. Convey exceptions in text as well as color if color is introduced.
- Display the applied scope alongside the report. The SLA, aging, and response reports accept a group selection; asset and change reports cover their respective inventories.
- Present dates in UTC using year-month-day and 24-hour time. Label timestamps and units explicitly. Use blank cells for absent data.
- Keep identifier fields visible so an analyst can locate the corresponding Freshservice record.

## Report definitions

| Report | Definition | Intended use |
|---|---|---|
| SLA breaches | Open tickets past their resolution deadline. | Identify items requiring escalation. |
| Ticket aging by group | Average elapsed hours from ticket creation to report time for open tickets and open ticket counts, grouped by assignment group. | Prioritize backlog review. |
| First response time | Average elapsed minutes from creation to recorded first response, and responded ticket counts. | Review service desk responsiveness. |
| Change calendar | Changes ordered by planned start with start, end, and status fields. | Coordinate planned work. |
| Asset inventory | Asset identifier, name, assigned requester, and recorded warranty expiration. | Plan equipment service and replacement. |
| Weekly CAB pack | Pending changes beginning in the selected week, with risk, impact, planned window, rollback, approval, and freeze conflict. | Prepare CAB discussion. |

Resolved and closed tickets are excluded from open-ticket measures. First-response measures use tickets with a recorded first response. SQL Server also provides first-response and resolution SLA metrics against the respective stored deadlines.

## Export requirements

CSV and Excel reports include the report title, filter description, column names, and rows in the same order as the table. CSV fields are quoted with embedded quotes escaped. Values with formula prefixes are neutralized in CSV exports. Excel stores cells as text to preserve identifiers and prevent formula interpretation. The CAB pack provides Markdown and Word formats containing the review week and change-level details.

## Review and distribution

Confirm the filter, count, and source identifiers before distributing a report. Restrict distribution to staff with a service need, particularly for asset assignments and agent information. Verify the export after opening it, including filter labels, timestamps, and representative values. Store approved exports under the service's applicable retention schedule.
