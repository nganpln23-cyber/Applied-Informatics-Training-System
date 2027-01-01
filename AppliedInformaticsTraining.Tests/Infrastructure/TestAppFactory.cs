using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AppliedInformaticsTraining.Tests.Infrastructure;

/// <summary>
/// Runs the real application (real SQL Server database AppliedInformaticsTraining_Test, real Identity,
/// antiforgery and authorization) in memory. Only the AI provider (<see cref="FakeAiProvider"/>) and the clock (<see cref="TestClock"/>) are replaced.
/// Environment "Testing" = production-like pipeline (no developer exception page, secure cookies).
/// </summary>
public class TestAppFactory : WebApplicationFactory<Program>
{
    public const string DatabaseName = "AppliedInformaticsTraining_Test";
    /// <summary>
    /// SQL Server used by the tests: LocalDB by default (Windows), or the server in the environment variable
    /// AIT_TEST_CONNECTION (Linux, GitHub Actions). The database name is always <see cref="DatabaseName"/>, because the
    /// tests delete and recreate that database on every run.
    /// </summary>
    public static readonly string ConnectionString = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(
        Environment.GetEnvironmentVariable("AIT_TEST_CONNECTION") is { Length: > 0 } server
            ? server
            : "Server=(localdb)\\mssqllocaldb;Trusted_Connection=True")
    {
        InitialCatalog = DatabaseName, MultipleActiveResultSets = true, CommandTimeout = 180
    }.ConnectionString;

    public FakeAiProvider Ai { get; } = new();
    public TestClock Clock { get; } = new();

    /// <summary>
    /// Program.cs reads the connection string and the seed settings while the builder is created, before
    /// ConfigureAppConfiguration runs, so they are passed as environment variables (read by CreateBuilder).
    /// </summary>
    private static readonly Dictionary<string, string?> Settings = new()
    {
        ["ConnectionStrings:DefaultConnection"] = ConnectionString,
        ["Seed:Admin:UserName"] = TestData.Admin,
        ["Seed:Admin:Email"] = "admin01@test.local",
        ["Seed:Admin:FullName"] = "Quản trị viên 01",
        ["Seed:Admin:Password"] = TestData.Password,
        ["Seed:DemoData"] = "true",
        ["Seed:DemoPassword"] = TestData.Password,
        ["AI:Enabled"] = "true",
        ["AI:ApiKey"] = "",
        ["Logging:LogLevel:Default"] = "Warning",
        ["Logging:LogLevel:Microsoft.EntityFrameworkCore"] = "Warning",
    };

    public TestAppFactory()
    {
        foreach (var (key, value) in Settings) Environment.SetEnvironmentVariable(key.Replace(":", "__"), value);
        // Fresh database for every test run: the app migrates and seeds it on start.
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(ConnectionString).Options;
        using var db = new ApplicationDbContext(options);
        db.Database.EnsureDeleted();
        // Create the schema with the project migrations before the app starts (the app then finds nothing to migrate).
        for (var attempt = 1; ; attempt++)
        {
            try { db.Database.Migrate(); break; }
            catch (Microsoft.Data.SqlClient.SqlException) when (attempt < 3) { Microsoft.Data.SqlClient.SqlConnection.ClearAllPools(); }
        }
        Microsoft.Data.SqlClient.SqlConnection.ClearAllPools();
        ClientOptions.BaseAddress = new Uri("https://localhost");
        ClientOptions.AllowAutoRedirect = false;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(Settings));
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IAiTextProvider>();
            services.AddSingleton<IAiTextProvider>(Ai);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }

    /// <summary>Guard: refuses to run when the app is not connected to the test database.</summary>
    public void AssertTestDatabase()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var name = db.Database.GetDbConnection().Database;
        if (name != DatabaseName) throw new InvalidOperationException($"Tests must run on {DatabaseName}, app uses {name}");
    }
}
