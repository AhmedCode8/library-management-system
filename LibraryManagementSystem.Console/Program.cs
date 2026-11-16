using LibraryManagementSystem.UI.Menus;
using LibraryManagementSystem.UI.Startup;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LibraryManagementSystem.UI
{
    internal static class Program
    {
        private static void Main(string[] args)
        {
            IConfiguration configuration = DependencyInjection.BuildConfiguration();

            var services = new ServiceCollection();
            services.AddLibraryServices(configuration);

            using ServiceProvider serviceProvider = services.BuildServiceProvider();
            using IServiceScope scope = serviceProvider.CreateScope();

            var mainMenu = scope.ServiceProvider.GetRequiredService<MainMenu>();
            mainMenu.Run();
        }
    }
}
