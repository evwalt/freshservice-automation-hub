using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Hub;

public sealed class HubDbFactory : IDesignTimeDbContextFactory<HubDb>
{
    public HubDb CreateDbContext(string[] args)
    {
        // Generate migrations from the production schema. No connection is opened during scaffolding.
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__SqlServer")
            ?? "Server=localhost;Database=Hub;Integrated Security=True;TrustServerCertificate=True";
        return new HubDb(new DbContextOptionsBuilder<HubDb>().UseSqlServer(connection).Options);
    }
}
