# Feature evaluation

The [Freshservice API v2 changelog](https://api.freshservice.com/) records OAuth support, employee offboarding APIs, and enhanced group membership approval states. The January and February 2026 entries also describe catalog-item additions to existing requests and additional journey request data. Evaluate these capabilities in the following order.

- Journey data and activity types can expose onboarding progress across multiple ticket and task steps. Evaluate how the hub could consume these fields and compare task completion metrics.
- Catalog-item additions can support late equipment requests without opening a duplicate service request. Validate item permissions and approval behavior.
- OAuth scopes can restrict each automation to its required resources. Prototype token refresh and compare credential rotation against API-key authentication.
- Employee offboarding can orchestrate deprovisioning across multiple service areas. Compare its task and approval lifecycle with the roster reconciliation workflow.
- Restricted group membership approval fields can represent pending access separately from approved membership. Evaluate the effect on reconciliation and audit reporting before enabling automated grants.

Adopt a capability after confirming tenant entitlement, rollback options, and acceptance tests with service owners.
