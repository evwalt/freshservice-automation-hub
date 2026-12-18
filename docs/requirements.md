# Requirements and acceptance criteria

| Requirement | Acceptance criteria |
|---|---|
| Freshservice integration | Basic API-key authentication, page/per_page traversal, Retry-After, typed responses |
| Synchronization | Persist tickets, assets, changes, agents, and groups; expose snapshots through service APIs |
| Onboarding | Three group-routed tasks, unauthorized requests rejected, duplicate event skipped |
| Routing | Configured category and subcategory map to the target group |
| Access | Preview roster differences, require matching approval token, apply changes and persist audit |
| Reporting | Accessible tables, group filter, CSV and Excel with filter context |
| CAB | Weekly pending changes, planned windows, risk, impact, rollback, approval, freeze flag and exports |
| Administration | PowerShell preview and approved execution |
| Deployment | IIS publish package, health route, release and rollback procedure |
