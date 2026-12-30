using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Aisaka.DataAccess;

public class AisakaDbContextFactory : IDesignTimeDbContextFactory<AisakaDbContext>
{
    public AisakaDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AisakaDbContext>();
        optionsBuilder.UseNpgsql("Host=localhost;Database=aisaka;Username=user;Password=pass");

        return new AisakaDbContext(optionsBuilder.Options);
    }
}
