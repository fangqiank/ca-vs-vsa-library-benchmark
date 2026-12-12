using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AcceptanceTests.Infrastructure;

/// <summary>
/// Hosts whichever app is referenced (CA or VSA) in-process.
/// Only relies on the test contract in spec/requirements.md section 6:
/// the app exposes Web.Api.Program and resolves time from the DI-registered TimeProvider.
/// </summary>
public sealed class AppFactory : WebApplicationFactory<Web.Api.Program>
{
    public TestClock Clock { get; } = new(ApiTest.Epoch);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }
}

[CollectionDefinition(nameof(AppCollection))]
public sealed class AppCollection : ICollectionFixture<AppFactory>;
