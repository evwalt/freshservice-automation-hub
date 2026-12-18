# Retirement plan

## Initiation and ownership

Retirement begins when the service owner approves a replacement workflow or confirms the automated functions are no longer required. The process automation team lead coordinates technical retirement, the access owner approves credential removal, and the records owner approves data retention and disposal.

## Inventory and dependencies

Identify the IIS site and application pool, database, integration account, webhook configuration, nightly worker, exported reports, administration scripts, roster source, and active service desk knowledge articles. List receiving owners for onboarding, routing, access review, asset reporting, and CAB preparation.

## Transition and retention

1. Inventory unresolved requests, open access changes, and scheduled CAB activities. Transfer ownership to the replacement service.
2. Export access audit records, required historical reports, configuration and event history into approved retention storage. Record backup location, access restrictions, and ownership.
3. Validate replacement handling of onboarding, routing, access review, inventory reports, and pending changes using representative transactions. Obtain service owner acceptance.
4. Schedule the retirement under a normal change, notify operators, and communicate updated operating procedures.

## Decommissioning

Disable the upstream webhook and stop the application so the scheduled worker stops. Confirm that the replacement receives new requests before revoking the hub credential. Remove application bindings and the application pool after transition acceptance. Archive the release revision, migrations, runbooks, approvals, and incident history. Dispose of the database and retained copies only after the records owner approves disposal under the applicable schedule.

## Verification and fallback

Confirm that no tasks or access mutations originate from the retired service, the replacement reports are available, and retained data can be retrieved by authorized staff. Check application monitoring and update the service inventory and knowledge base.

If replacement validation fails before credential revocation and data disposal, restore the previous configuration and service, enable webhook delivery under change approval, and reconcile operations performed during transition. Close the retirement change after service owner and records owner sign-off.
