using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using UBumper.Abstractions.Updates.Monitoring;
using UBumper.Application;
using UBumper.Desktop.ViewModels;
using UBumper.GitHub;
using UBumper.Persistence;
using UBumper.Platform;
using UBumper.Scheduling;
using UBumper.UnityCli;

namespace UBumper.Desktop.Tests;

public sealed class CompositionTests
{
    [Fact]
    public void BuildServiceProvider_ResolvesEveryService_WhenComposedLikeProgram()
    {
        // Arrange
        HostApplicationBuilder builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Services.AddLogging();
        builder.Services
            .AddApplication()
            .AddUnityCli()
            .AddGitHub()
            .AddPersistence()
            .AddPlatform()
            .AddScheduling()
            .AddDesktop();

        // Act
        using ServiceProvider provider = builder.Services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        IEnumerable<IHostedService> hostedServices = provider.GetServices<IHostedService>();
        TrayViewModel tray = provider.GetRequiredService<TrayViewModel>();
        IUpdateCheckTrigger trigger = provider.GetRequiredService<IUpdateCheckTrigger>();

        // Assert
        Assert.NotEmpty(hostedServices);
        Assert.NotNull(tray);
        Assert.NotNull(trigger);
    }
}
