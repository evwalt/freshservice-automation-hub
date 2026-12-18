# Change record

Normal change CHG-HUB-001 introduces onboarding automation, access reconciliation, reporting, and CAB preparation. The service desk supervisor owns the change. The service owner and security reviewer approve the deployment through CAB.

Risk is moderate because incorrect routing or group changes could delay onboarding or grant inappropriate access. Schedule outside the filing-season freeze, review configured groups and roster, take a database backup, run tests, publish the release, and confirm the health endpoint and sample transactions. Roll back to the previous package and database backup if validation fails. Disable the webhook upstream during rollback and reconcile already executed external writes from audit records.
