# IIS deployment

## Prepare the host

Install IIS on the target Windows Server, and then install the .NET 10 ASP.NET Core Hosting Bundle. Restart IIS to register the ASP.NET Core Module. Enable the WebSocket Protocol feature for interactive Blazor server circuits. Request a DNS name, TLS certificate, and network access to SQL Server and the Freshservice API endpoint.

Create a dedicated application pool using No Managed Code, integrated pipeline mode, and a least-privilege identity. Grant the identity read access to the release directory and write access only to approved application data and diagnostic log locations.

## Publish and configure

Publish the release from the repository root.

```sh
dotnet publish src/Hub -c Release -p:PublishProfile=IIS
```

Retain the published release artifact and revision with the change record. Create the IIS site or application pointing to the published directory and assign the dedicated pool. The supplied web.config configures the ASP.NET Core Module.

Set the following in the protected host configuration, using the approved service account and integration credentials.

| Environment setting | Purpose |
|---|---|
| ConnectionStrings__SqlServer | SQL Server connection string for the operational database. |
| Freshservice__BaseUrl | Freshservice API v2 URL with a trailing slash. |
| Freshservice__ApiKey | Authorized API credential. |
| Webhook__Secret | Shared secret matching the incoming Workflow Automator header. |
| Onboarding__Access, Onboarding__Equipment, Onboarding__Accounts | Approved target group IDs. |
| Routing__Hardware__Laptop | Example category-based group routing configuration. |
| Freeze__Start, Freeze__End | UTC filing-season boundaries. |

Bind HTTPS and restrict inbound access to the service desk network and explicitly allowed webhook sender. Confirm that the SQL identity can read and write its application tables. Arrange migration permissions and review the schema changes before startup. The hub applies EF Core migrations at startup.

Configure the application pool for AlwaysRunning, enable application preload, and review idle timeout and recycling settings so the scheduled synchronization worker stays active. Coordinate planned recycling with webhook and report usage.

## Authentication configuration

For Windows Authentication, install and enable the IIS feature, disable anonymous access for the internal site, and restrict access to authorized operator groups through IIS authorization rules. Restrict a dedicated webhook ingress to the required endpoint when the upstream sender cannot authenticate with Windows credentials. Establish TLS and network controls on both entry points and verify the webhook secret independently.

## Release verification

1. Save the prior package and take a compatible database backup. Disable the source webhook while installing the release.
2. Stop the application pool, copy the approved published files, apply host settings, and start the pool.
3. Check /health, the application startup log, and completed synchronization. Confirm the expected database objects and sample report data.
4. Open the interactive reports and CAB pages, change a filter, and confirm the WebSocket or supported interactive connection remains active.
5. Verify CSV, Excel, and CAB exports. Submit an approved roster preview and test the configured onboarding route using a representative request.
6. Restore upstream delivery, verify the service entry points, and record completion and findings in the change record.

## Diagnosis and rollback

For startup failures, inspect Windows Event Viewer and the ASP.NET Core Module diagnostics. Verify hosting bundle registration, application pool identity, environment configuration, and SQL connectivity. Review application logs for Freshservice authentication or throttling errors. Enable module startup logging temporarily when needed, restricting access to its output.

If release acceptance fails, stop upstream webhook delivery and the application pool. Restore the previous release files, protected settings, and matching database backup when the schema has changed. Confirm the prior service is healthy and reconcile external operations that occurred during the change. Document the reversal and verify service acceptance before restoring webhook delivery.
