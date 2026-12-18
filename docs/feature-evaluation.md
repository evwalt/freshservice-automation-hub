# Feature evaluation

## Evaluation objective

The process automation team should favor supported Freshservice features where they reduce custom maintenance and preserve required controls. Each capability is evaluated against staff workload, access governance, reliability during filing season, supportability, and change risk.

## Workflow automation

Workflow Automator provides event-based and scheduled workflows with conditions and actions assembled through an administrative interface. It supports web requests to external services. The hub's onboarding and category routing can use this capability as their upstream trigger.

**Recommendation:** Adopt for event delivery and native, straightforward category assignment where it meets the service desk's routing rules. Retain the hub's application services for managed cross-resource processing, reporting, and audit requirements. Validate configured event IDs, conditional paths, webhook authentication, and replay behavior before the change goes to CAB. [Freshservice workflow documentation](https://support.freshservice.com/support/solutions/articles/232139-create-workflows-using-workflow-automator)

## Cross-system orchestration

Orchestration Center supplies actions for third-party identity, cloud, and business applications that can be invoked through Workflow Automator. It can support onboarding and service request fulfillment spanning multiple systems.

**Recommendation:** Pilot approved provisioning actions in a development identity environment. Compare transaction consumption, permissions, observable failures, and recovery procedures against the hub's task-based fulfillment. Require access owner approval, least-privilege integration identities, and a manual exception queue before adopting identity mutations. [Freshservice Orchestration Center documentation](https://support.freshservice.com/support/solutions/articles/50000002961-introducing-orchestration-center)

## Sandbox

Freshservice Sandbox offers a separate environment for evaluating administrative configuration. Config sets can transfer supported administrative changes between instances.

**Recommendation:** Use the sandbox for workflow configuration reviews, operator training, and pre-CAB demonstrations. Document dependencies on groups, connected applications, and webhook destinations. Verify the assembled configuration and use approved config sets for controlled promotion, with credentials and environment-specific identifiers reviewed on each target. [Sandbox overview](https://support.freshservice.com/support/solutions/articles/50000009707) and [config sets](https://support.freshservice.com/support/solutions/articles/50000009713)

## Freddy AI

Freshservice offers AI capabilities for employee self-service, assistance to service agents, and operational insight. These capabilities may help analysts find relevant knowledge and triage routine service requests.

**Recommendation:** Begin with agent-assisted knowledge article retrieval and response drafting, with staff reviewing suggestions before use. Evaluate a representative set of routine, anonymized requests for correct routing, factual accuracy, escalation quality, and handling of sensitive information. Require staff approval for access, change, and incident decisions. Review security, privacy, plan entitlement, and cost with the service owner before enabling broader agent actions or insights. [Freddy AI for Freshservice](https://www.freshworks.com/assets/resources/AI-ITSM-Guide.pdf)

## Additional API opportunities

Review the [Freshservice API v2 changelog](https://api.freshservice.com/) as part of quarterly platform maintenance. Its changes include OAuth support, employee offboarding APIs, and enhanced group membership approval states. Catalog-item additions may support late equipment requests within an existing service request, and journey data may help track onboarding activity across multiple steps.

- Prototype OAuth scopes and token refresh with the integration's required resources.
- Compare offboarding task and approval behavior to the roster reconciliation process.
- Incorporate restricted membership approval status into access review after confirming its semantics.
- Evaluate catalog additions and journey reporting against representative service requests and completion milestones.

## Decision and next steps

Prioritize Workflow Automator and sandbox configuration management in the next release cycle. Pilot Orchestration Center with the identity owner and evaluate Freddy AI under the organization's AI governance process. Record entitlement, security review, implementation effort, expected operational benefit, acceptance criteria, and backout options in each proposed change.
