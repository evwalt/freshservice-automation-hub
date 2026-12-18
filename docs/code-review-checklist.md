# Code review checklist

- Check API endpoint, envelope, field names, and status codes against the public Freshservice API documentation.
- Validate cancellation, pagination, retry behavior, and duplicate-event handling.
- Review every access mutation against the approved roster and preservation of existing privileges.
- Check migration reversibility, provider-specific SQL, and UTC reporting.
- Run unit and integration tests, inspect exports, and verify keyboard navigation.
- Confirm secrets are externalized, audit records are useful, and rollback instructions match the package.
