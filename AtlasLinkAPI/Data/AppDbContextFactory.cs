using System.IO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace AtlasLinkAPI.Data
{
    /// <summary>
    /// Design-time DbContext factory for EF Core tools (migrations).
    /// Prevents "Unable to create a DbContext" errors at design time.
    /// </summary>
    public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            // When running `dotnet ef` / PMC commands, the working directory can vary (solution folder vs. project folder).
            // Try to locate the folder that contains appsettings.json.
            var basePath = FindBasePathWithAppSettings(Directory.GetCurrentDirectory());

            var configuration = new ConfigurationBuilder()
                .SetBasePath(basePath)
                .AddJsonFile("appsettings.json", optional: false)
                .AddJsonFile("appsettings.Development.json", optional: true)
                .AddEnvironmentVariables()
                .Build();

            var cs = configuration.GetConnectionString("DefaultConnection");
            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            optionsBuilder.UseSqlServer(cs);

            return new AppDbContext(optionsBuilder.Options);
        }

        private static string FindBasePathWithAppSettings(string startDir)
        {
            var dir = startDir;
            for (var i = 0; i < 5; i++)
            {
                if (File.Exists(Path.Combine(dir, "appsettings.json")))
                    return dir;

                // Common structure: <solution>/AtlasLink/AtlasLinkAPI
                var candidate = Path.Combine(dir, "AtlasLink", "AtlasLinkAPI");
                if (File.Exists(Path.Combine(candidate, "appsettings.json")))
                    return candidate;

                // Another common structure: <solution>/AtlasLinkAPI
                candidate = Path.Combine(dir, "AtlasLinkAPI");
                if (File.Exists(Path.Combine(candidate, "appsettings.json")))
                    return candidate;

                var parent = Directory.GetParent(dir)?.FullName;
                if (string.IsNullOrWhiteSpace(parent))
                    break;
                dir = parent;
            }

            // Fallback to startDir (will throw a clear error if appsettings.json is missing)
            return startDir;
        }
    }
}
