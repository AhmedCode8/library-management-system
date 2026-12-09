using System.Text.Json;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.Business.Services;
using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DataAccess.Extensions.Contracts;
using LibraryManagementSystem.DataAccess.Repositories;
using LibraryManagementSystem.MauiUI.Views;
using LibraryManagementSystem.MauiUI.Views.Cataloging;
using LibraryManagementSystem.MauiUI.Views.ElectronicBooks;
using LibraryManagementSystem.MauiUI.Views.Inventory;
using LibraryManagementSystem.MauiUI.Views.Journals;
using LibraryManagementSystem.MauiUI.Views.Membership;
using LibraryManagementSystem.MauiUI.Views.PrintedBooks;
using Microsoft.Extensions.Configuration;

namespace LibraryManagementSystem.MauiUI.Startup;

/// <summary>
/// Centralizes configuration loading and DI registration for DataAccess, Business, and MAUI Pages.
/// </summary>
public static class DependencyInjection
{
    private const string ConfigFileName = "appsettings.json";
    private const string ConnectionStringName = "DefaultConnection";

    public static IServiceCollection AddLibraryMauiServices(this IServiceCollection services)
    {
        IConfiguration configuration = BuildConfiguration();
        string connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' is missing or empty in '{ConfigFileName}'.");

        services.AddSingleton(configuration);

        // 1. DataAccess Layer (Repositories)
        services.AddTransient<IMemberTypeRepository>(_ => new MemberTypeRepository(connectionString));
        services.AddTransient<IMemberRepository>(_ => new MemberRepository(connectionString));
        services.AddTransient<IWorkRepository>(_ => new WorkRepository(connectionString));
        services.AddTransient<IAuthorRepository>(_ => new AuthorRepository(connectionString));
        services.AddTransient<IWorkAuthorRepository>(_ => new WorkAuthorRepository(connectionString));
        services.AddTransient<IBookElecRepository>(_ => new BookElecRepository(connectionString));
        services.AddTransient<IJournalRepository>(_ => new JournalRepository(connectionString));
        services.AddTransient<IArticleRepository>(_ => new ArticleRepository(connectionString));
        services.AddTransient<IPublisherRepository>(_ => new PublisherRepository(connectionString));
        services.AddTransient<IBookPrintRepository>(_ => new BookPrintRepository(connectionString));
        services.AddTransient<IPhysicalItemRepository>(_ => new PhysicalItemRepository(connectionString));

        // 2. Business Layer (Services)
        services.AddTransient<IMemberTypeService, MemberTypeService>();
        services.AddTransient<IMemberService, MemberService>();
        services.AddTransient<IWorkService, WorkService>();
        services.AddTransient<IAuthorService, AuthorService>();
        services.AddTransient<IWorkAuthorService, WorkAuthorService>();
        services.AddTransient<IBookElecService, BookElecService>();
        services.AddTransient<IJournalService, JournalService>();
        services.AddTransient<IArticleService, ArticleService>();
        services.AddTransient<IPublisherService, PublisherService>();
        services.AddTransient<IBookPrintService, BookPrintService>();
        services.AddTransient<IPhysicalItemService, PhysicalItemService>();

        // 3. Presentation Layer (Shell & Module Pages)
        services.AddSingleton<AppShell>();
        services.AddTransient<DashboardPage>();

        // Membership Module (Policies, OP-01, OP-02)
        services.AddTransient<MemberTypesPage>();
        services.AddTransient<MemberRegistrationPage>();
        services.AddTransient<MemberEligibilityPage>();

        // Cataloging Module (OP-03, OP-04)
        services.AddTransient<WorksPage>();
        services.AddTransient<AuthorsAndContributorsPage>();

        // ElectronicBooks Module (OP-05)
        services.AddTransient<ElectronicBooksPage>();

        // Journals & Articles Module (OP-06)
        services.AddTransient<JournalsAndArticlesPage>();

        // PrintedBooks & Publishers Module (OP-07)
        services.AddTransient<PrintedBooksPage>();

        // Inventory & Barcode Replacement Module (OP-08, OP-09)
        services.AddTransient<PhysicalItemsPage>();
        services.AddTransient<BarcodeReplacementPage>();

        // Future Modules (Loans, Reservations, Fines) register here following the exact same pattern.

        return services;
    }

    private static IConfiguration BuildConfiguration()
    {
        string? configPath = ResolveConfigPath();
        if (configPath is null)
        {
            throw new FileNotFoundException(
                $"Configuration file '{ConfigFileName}' was not found in '{AppContext.BaseDirectory}'.");
        }

        var settings = FlattenJsonFile(configPath);
        return new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();
    }

    private static string? ResolveConfigPath()
    {
        string[] candidates =
        [
            Path.Combine(AppContext.BaseDirectory, ConfigFileName),
            Path.Combine(Directory.GetCurrentDirectory(), ConfigFileName),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "LibraryManagementSystem.Console", ConfigFileName)
        ];

        foreach (string path in candidates)
        {
            string fullPath = Path.GetFullPath(path);
            if (File.Exists(fullPath))
            {
                return fullPath;
            }
        }

        return null;
    }

    private static Dictionary<string, string?> FlattenJsonFile(string filePath)
    {
        var result = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        using FileStream stream = File.OpenRead(filePath);
        using JsonDocument document = JsonDocument.Parse(stream);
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
