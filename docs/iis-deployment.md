# IIS deployment

## Prepare the host

Install the .NET 10 ASP.NET Core Hosting Bundle on Windows Server after installing IIS. Restart IIS so that the ASP.NET Core Module is registered. Enable the WebSocket Protocol feature for interactive Blazor circuits.

## Publish and configure

Run `dotnet publish src/Hub -c Release -p:PublishProfile=IIS`. Create an IIS site pointing to the published directory. Use a dedicated application pool with No Managed Code, integrated pipeline mode, and a least-privilege identity. Grant read access to the release directory and write access only to the application data directory. Configure SQL Server connectivity and the Freshservice API key and webhook secret through protected environment settings. Bind HTTPS and restrict inbound access to the service desk network.

For Windows Authentication, install and enable the IIS Windows Authentication feature. Disable anonymous access for the internal site and configure authorized operators through IIS authorization rules. Expose the webhook through a separate restricted binding if the upstream sender cannot authenticate with Windows credentials.

## Verify and roll back

Check `/health`, confirm synchronization, open the reports screen, and validate a WebSocket connection. Save the previous release and take a database backup before deployment. On failure, stop the app pool, restore the previous files and matching database backup if the schema changed, restart the pool, and repeat the checks.
