using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using XMLProject.ViewModel;
using XMLProject.Services;

namespace XMLProject;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    public App()
    {
        var services = new ServiceCollection();
        ConfigureServices(services);
        Services = services.BuildServiceProvider();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IDialogService, FileDialogService>();
        services.AddSingleton<IParser, AmountParser>();
        services.AddSingleton<IXsltTransformer, XsltTransformer>();
        services.AddSingleton<IPayrollService, PayrollService>();
        services.AddTransient<MainViewModel>();
    }
}
