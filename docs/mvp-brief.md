# MVP brief

| Field | Value |
|---|---|
| Service | Freshservice Automation Hub |
| Business owner | Service desk supervisor |
| Technical owner | Process automation team lead |
| Delivery model | Incremental release with acceptance review |

## Problem

A tax agency must handle onboarding, access changes, application support, and equipment requests while maintaining the availability of taxpayer services. Filing-season demand leaves fewer staff hours for repetitive administration and increases the impact of unplanned changes. Manually creating tasks from service requests, comparing access rosters, and assembling weekly change packs introduces avoidable delays and opportunities for inconsistent decisions.

## Users and responsibilities

| User | Need |
|---|---|
| Service desk analyst | Route incoming requests, track aging tickets, and verify completion of onboarding tasks. |
| Access administrator | Compare current agent privileges to an authoritative roster and carry out approved changes. |
| Asset custodian | Identify assigned equipment, upcoming warranty expirations, and reassignment needs. |
| Service desk supervisor | Monitor response and resolution performance by group and prioritize backlog. |
| Change coordinator and CAB | Review planned changes against risk, approval, rollback, and filing-season schedules. |
| Application support team | Maintain integration configuration, diagnose failed operations, and deploy releases. |

## MVP scope

Deliver a shared application service layer with the Freshservice API v2 client, normalized SQL persistence, nightly synchronization, and HTTP endpoints. Support onboarding task creation, category routing, agent reconciliation, bulk administration, and read-only operational reporting through Blazor. Supply portable reports and weekly CAB packs, along with versioned migrations, deployment instructions, and automated verification.

The service desk owns fulfillment and exception handling. The access owner approves roster-driven privileges, and CAB owns change decisions. The automation records or presents those decisions and carries out its defined operations.

## Success measures

These measures serve as release acceptance targets.

| Measure | Target | Evidence |
|---|---|---|
| Onboarding consistency | Every valid onboarding event creates one task each for access, equipment, and accounts, assigned to their configured groups. | Webhook tests and measurement script. |
| Duplicate protection | Resubmission of a completed event creates zero additional tasks. | Idempotency test and measurement script. |
| Access control | An approved reconciliation applies the previewed changes and records an audit entry for every completed agent change. | Access tests and audit verification. |
| Ticket and asset currency | Nightly refresh advances resource checkpoints after successful synchronization. | Incremental synchronization tests. |
| Reporting integrity | The displayed and exported report use the same filter and column definitions. | Component and export tests. |
| Change review | Every scheduled pending change within the selected week includes risk, impact, rollback, approval, and a freeze conflict indicator. | CAB tests and export inspection. |

## Delivery and continual improvement

Demonstrate the six operational flows against representative service desk records before authorizing release. Capture operator feedback after the first weekly CAB review. Compare routing correctness, outstanding manual exceptions, and report consumption against the acceptance targets. Prioritize improvements by workload saved, service impact, and access risk. Maintain the requirement and verification links in [requirements.md](requirements.md), and use the [change record](change-record.md) for release approval.
