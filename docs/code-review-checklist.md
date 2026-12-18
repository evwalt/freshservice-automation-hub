# Code review checklist

The author supplies a linked requirement, focused diff, verification output, and the proposed release or migration sequence. The reviewer records findings with severity, location, and a requested correction. Resolve blocking findings before approving the change.

## Functional correctness and maintainability

- [ ] Confirm the service behavior and error handling match the linked acceptance criteria.
- [ ] Keep controllers and Blazor components focused on transport or presentation. Place business decisions in application services.
- [ ] Use descriptive C# names, conventional formatting, and small, cohesive files. Explain non-obvious decisions where the code is maintained.
- [ ] Verify representative success, failure, cancellation, and retry scenarios. Assess partial external writes and repeated requests.

## Integration and access security

- [ ] Check endpoint paths, envelopes, fields, and HTTP status codes against the [Freshservice API v2 reference](https://api.freshservice.com/).
- [ ] Confirm API keys, shared secrets, and connection strings come from protected configuration.
- [ ] Check dependency vulnerability warnings and review changes to authentication, shared-secret verification, and webhook idempotency.
- [ ] Confirm access preview is read-only, approval is checked before writes, and audit records identify completed changes.
- [ ] Check that repeated pages or API throttling do not skip records. Validate Retry-After behavior.

## Data and reporting

- [ ] Review resource keys, foreign keys, indexes, column lengths, nullability, and database migration ordering.
- [ ] Verify SQL Server object definitions and SQLite compatibility. Confirm a recovery path for schema changes.
- [ ] Check source-to-report field mapping, UTC interpretation, group filters, SLA deadlines, and treatment of missing values.
- [ ] Inspect CSV quoting and spreadsheet cell handling. Confirm visible filter and captions match the exported data.

## Verification and operations

- [ ] Run the release build and xUnit, bUnit, and applicable provider integration suites.
- [ ] Exercise the affected API and Blazor flow, including keyboard navigation and error responses.
- [ ] Review configuration changes, deployment notes, and backout steps. Confirm the knowledge article reflects the current operator workflow.
- [ ] Confirm the change record includes release revision, test evidence, impact review, and responsible owners.

## Disposition

Record the reviewer, revision, linked change, findings, retest evidence, and approval decision in the repository review or release record. Escalate unresolved high-impact findings to the technical and service owners.
