using System.Text.Json;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.Business.Services;
using LibraryManagementSystem.DataAccess.Extensions.Contracts;
using LibraryManagementSystem.DataAccess.Repositories;
using LibraryManagementSystem.UI.Menus;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LibraryManagementSystem.UI.Startup
{
    /// <summary>
    /// Configures application settings and registers dependencies in the DI container.
    /// </summary>
    public static class DependencyInjection
    {
        private const string ConfigFileName = "appsettings.json";
        private const string ConnectionStringName = "DefaultConnection";

        /// <summary>
        /// Loads configuration settings from appsettings.json.
        /// </summary>
        public static IConfiguration BuildConfiguration()
        {
            string basePath = AppContext.BaseDirectory;
            string configPath = Path.Combine(basePath, ConfigFileName);

            if (!File.Exists(configPath))
            {
                string currentDirConfig = Path.Combine(Directory.GetCurrentDirectory(), ConfigFileName);
                if (File.Exists(currentDirConfig))
                {
                    configPath = currentDirConfig;
                }
                else
                {
                    throw new FileNotFoundException($"Configuration file '{ConfigFileName}' was not found at '{configPath}'.");
                }
            }

            var settings = FlattenJsonFile(configPath);

            return new ConfigurationBuilder()
                .AddInMemoryCollection(settings)
                .Build();
        }

        /// <summary>
        /// Registers DataAccess repositories, Business services, and UI components.
        /// </summary>
        public static IServiceCollection AddLibraryServices(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            string? connectionString = configuration.GetConnectionString(ConnectionStringName);
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    $"Connection string '{ConnectionStringName}' is missing or empty in '{ConfigFileName}'.");
            }

            services.AddSingleton(configuration);

            // DataAccess Layer
            services.AddScoped<IMemberTypeRepository>(_ => new MemberTypeRepository(connectionString));
            services.AddScoped<IMemberRepository>(_ => new MemberRepository(connectionString));

            // Business Layer
            services.AddScoped<IMemberTypeService, MemberTypeService>();
            services.AddScoped<IMemberService, MemberService>();

            // Presentation Layer
            services.AddScoped<MainMenu>();

            return services;
        }

        private static Dictionary<string, string?> FlattenJsonFile(string filePath)
        {
            var result = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            using var stream = File.OpenRead(filePath);
            using var document = JsonDocument.Parse(stream);

            FlattenElement(document.RootElement, string.Empty, result);
            return result;
        }

        private static void FlattenElement(JsonElement element, string prefix, Dictionary<string, string?> target)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.Object:
                    foreach (JsonProperty property in element.EnumerateObject())
                    {
                        string key = string.IsNullOrEmpty(prefix) ? property.Name : $"{prefix}:{property.Name}";
                        FlattenElement(property.Value, key, target);
                    }
                    break;

                case JsonValueKind.Array:
                    int index = 0;
                    foreach (JsonElement item in element.EnumerateArray())
                    {
                        FlattenElement(item, $"{prefix}:{index}", target);
                        index++;
                    }
                    break;

                case JsonValueKind.Null:
                    target[prefix] = null;
                    break;

                default:
                    target[prefix] = element.ToString();
                    break;
            }
        }
    }
}
