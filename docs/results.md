# Results

Measured December 18, 2026 at revision 601486b on macOS-13.7.8-x86_64-i386-64bit-Mach-O (x86_64) using the local Freshservice fixture API and SQLite.

- Onboarding created 3 routed tasks in 110.5 ms; replay created 0.
- Roster reconciliation previewed 2 agent changes, applied 2 in 87.7 ms, and recorded 2 audit entries.
- SLA breaches CSV request: 37.7 ms (1 data row).
- Ticket aging CSV request: 11.3 ms (1 data row).
- First response CSV request: 10.0 ms (1 data row).
- Change calendar CSV request: 19.7 ms (1 data row).
- Asset inventory CSV request: 12.6 ms (1 data row).

Each timing measures an HTTP request, including application work and local response transfer.
