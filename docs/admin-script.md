# PowerShell administration

Run the script with `-WhatIf` to preview the affected asset and agent IDs. Remove the switch after approval. The script assigns assets using PUT and deactivates agents using the Freshservice DELETE agent endpoint.

Verified December 18, 2026 against the local API fixture: preview left asset 301 assigned to requester 401; the approved execution assigned it to requester 501 and set agent 402 inactive. Both requests returned success.
