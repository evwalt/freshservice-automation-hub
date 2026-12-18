# Feature evaluation

The [Freshservice API v2 changelog](https://api.freshservice.com/) records OAuth support, employee offboarding APIs, and enhanced group membership approval states. Evaluate these capabilities in the following order.

- OAuth scopes can restrict each automation to its required resources. Prototype token refresh and compare credential rotation against API-key authentication.
- Employee offboarding can orchestrate deprovisioning across multiple service areas. Compare its task and approval lifecycle with the roster reconciliation workflow.
- Restricted group membership approval fields can represent pending access separately from approved membership. Evaluate the effect on reconciliation and audit reporting before enabling automated grants.

Adopt a capability after confirming tenant entitlement, rollback options, and acceptance tests with service owners.
