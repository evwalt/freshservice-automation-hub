# Results

Measured on macOS-13.7.8-x86_64-i386-64bit-Mach-O (x86_64) using the local Freshservice fixture API and SQLite.

- Onboarding created 3 routed tasks in 97.9 ms; replay created 0.
- Roster reconciliation previewed 2 agent changes, applied 2 in 83.7 ms, and recorded 2 audit entries.
- SLA breaches CSV request: 37.2 ms (1 data row).
- Ticket aging CSV request: 10.5 ms (1 data row).
- First response CSV request: 9.3 ms (1 data row).
- Change calendar CSV request: 16.4 ms (1 data row).
- Asset inventory CSV request: 12.6 ms (1 data row).

Each timing measures an HTTP request, including application work and local response transfer.

PowerShell preview preserved asset 301 and agent 402. Execution assigned asset 301 to requester 501 and deactivated agent 402. Both development services shut down successfully.
