using System.Globalization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Serilog;
using Serilog.Events;
using web.BgWorkers;
using web.Components;
using web.Components.Dexcom;
using web.Components.Ui;
using web.Data;
using web.Data.Seeds;
using web.Infrastructure.Configuration;
using web.Infrastructure.ErrorHandling;
using web.Infrastructure.Http;
using web.Infrastructure.LegacyData;
using web.Infrastructure.LegacyData.Interfaces;
using web.Infrastructure.Logging;
using web.Infrastructure.Storage;
using web.Infrastructure.Time;
using web.Managers.Calendars;
using web.Managers.Calendars.Interfaces;
using web.Managers.FamilyLists;
using web.Managers.FamilyLists.Interfaces;
using web.Managers.FamilyLists.Rules;
using web.Managers.Glucose;
using web.Managers.Glucose.Interfaces;
using web.Managers.GlucoseClaims;
using web.Managers.GlucoseClaims.Interfaces;
using web.Managers.GlucoseDevices;
using web.Managers.GlucoseDevices.Interfaces;
using web.Managers.Households;
using web.Managers.Households.Interfaces;
using web.Managers.MealPlanAi;
using web.Managers.MealPlanAi.Interfaces;
using web.Managers.MealPlans;
using web.Managers.MealPlans.Interfaces;
using web.Managers.PrintJobs;
using web.Managers.PrintJobs.Interfaces;
using web.Managers.PrintJobs.Rules;
using web.Managers.Recipes;
using web.Managers.Recipes.Interfaces;
using web.Managers.Recipes.Rules;
using web.Managers.SchoolCalendars;
using web.Managers.SchoolCalendars.Interfaces;
using web.Managers.SchoolSchedules;
using web.Managers.SchoolSchedules.Interfaces;
using web.Managers.ShoppingLists;
using web.Managers.ShoppingLists.Interfaces;
using web.Repositories.CalendarPreferences;
using web.Repositories.CalendarPreferences.Interfaces;
using web.Repositories.CalendarSnapshots;
using web.Repositories.CalendarSnapshots.Interfaces;
using web.Repositories.Dinners;
using web.Repositories.Dinners.Interfaces;
using web.Repositories.FamilyLists;
using web.Repositories.FamilyLists.Interfaces;
using web.Repositories.FixedItems;
using web.Repositories.FixedItems.Interfaces;
using web.Repositories.GlucoseClaimFiles;
using web.Repositories.GlucoseClaimFiles.Interfaces;
using web.Repositories.GlucoseClaimProfiles;
using web.Repositories.GlucoseClaimProfiles.Interfaces;
using web.Repositories.GlucoseClaims;
using web.Repositories.GlucoseClaims.Interfaces;
using web.Repositories.GlucoseDevices;
using web.Repositories.GlucoseDevices.Interfaces;
using web.Repositories.GlucosePreferences;
using web.Repositories.GlucosePreferences.Interfaces;
using web.Repositories.GoogleAccounts;
using web.Repositories.GoogleAccounts.Interfaces;
using web.Repositories.GroceryRules;
using web.Repositories.GroceryRules.Interfaces;
using web.Repositories.Households;
using web.Repositories.Households.Interfaces;
using web.Repositories.LegacyImports;
using web.Repositories.LegacyImports.Interfaces;
using web.Repositories.Logs;
using web.Repositories.Logs.Interfaces;
using web.Repositories.MambenoIngredientSnapshots;
using web.Repositories.MambenoIngredientSnapshots.Interfaces;
using web.Repositories.MealPlanAiPreferences;
using web.Repositories.MealPlanAiPreferences.Interfaces;
using web.Repositories.MealPlanPreferences;
using web.Repositories.MealPlanPreferences.Interfaces;
using web.Repositories.RecipeBookSnapshots;
using web.Repositories.RecipeBookSnapshots.Interfaces;
using web.Repositories.SchoolCalendarCaches;
using web.Repositories.SchoolCalendarCaches.Interfaces;
using web.Repositories.SchoolSchedules;
using web.Repositories.SchoolSchedules.Interfaces;
using web.Repositories.ShoppingMarks;
using web.Repositories.ShoppingMarks.Interfaces;
using web.Services.ClaimForm;
using web.Services.ClaimForm.Interfaces;
using web.Services.Dexcom;
using web.Services.Dexcom.Interfaces;
using web.Services.Google;
using web.Services.Google.Interfaces;
using web.Services.Mambeno.Interface;
using web.Services.OpenAIService.Configuration;
using web.Services.OpenAIService.Interfaces;
using web.Services.Print.Interface;
using web.Services.RecipeBook;
using web.Services.RecipeBook.Interfaces;
using web.Services.SchoolCalendar;
using web.Services.SchoolCalendar.Interfaces;
using MambenoClient = web.Services.Mambeno.Mambeno;
using OpenAIClient = web.Services.OpenAIService.OpenAIService;
using PrintClient = web.Services.Print.Print;

// Danish everywhere: dates, numbers (decimal comma) and week numbers.
var danish = CultureInfo.GetCultureInfo("da-DK");
CultureInfo.DefaultThreadCurrentCulture = danish;
CultureInfo.DefaultThreadCurrentUICulture = danish;

var builder = WebApplication.CreateBuilder(args);

// Serilog and the log database (logging.md). ConnectionStrings:Logs moves log.db, e.g. out of OneDrive during development.
var logDatabaseSettings = new LogDatabaseSettings(builder.Environment.ContentRootPath, builder.Configuration.GetConnectionString("Logs"));
Directory.CreateDirectory(Path.GetDirectoryName(logDatabaseSettings.DatabasePath)!);
builder.Services.AddSingleton(logDatabaseSettings);
// preserveStaticLogger: each host gets its own logger instead of the static Log.Logger (which the code never uses),
// so test hosts running side by side never write to, or close, each other's log.
builder.Host.UseSerilog(preserveStaticLogger: true, configureLogger: (_, _, loggerConfiguration) => loggerConfiguration
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
    // One line per call to an external system (every minute for Dexcom) would fill log.db.
    .MinimumLevel.Override("System.Net.Http.HttpClient", LogEventLevel.Warning)
    // The keys lie unencrypted in app.db, which is fine on a home device, so no warning about it.
    .MinimumLevel.Override("Microsoft.AspNetCore.DataProtection", LogEventLevel.Error)
    // The generated Mambeno and print clients log every failure themselves (the print client also every call at Debug). The managers
    // log each failure once with its context, and the print manager checks a job every 3 seconds, so only the clients' errors.
    .MinimumLevel.Override("web.Services.Mambeno", LogEventLevel.Error)
    .MinimumLevel.Override("web.Services.Print", LogEventLevel.Error)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.SQLite(
        sqliteDbPath: logDatabaseSettings.DatabasePath,
        tableName: LogDatabaseSettings.TableName,
        storeTimestampInUtc: true,
        maxDatabaseSize: LogDatabaseSettings.SinkMaxSizeMegabytes,
        rollOver: false));

// The pages are Blazor components (they replace views). Controllers are only used for addresses that are not pages.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options => options.DetailedErrors = builder.Environment.IsDevelopment());
builder.Services.AddControllers();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// App-wide settings: the household's time zone and the defaults for new screens.
builder.Services.AddOptions<FamilyHubOptions>()
    .Bind(builder.Configuration.GetSection(FamilyHubOptions.SectionName))
    .ValidateDataAnnotations()
    .Validate(o => TimeZoneResolver.TryFind(o.TimeZone, out _), "FamilyHub:TimeZone er ikke en kendt tidszone (brug fx 'Europe/Copenhagen').")
    .ValidateOnStart();

// Clock.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IHubClock, HubClock>();

// ASP.NET's keys (they protect the Google tokens) live in app.db, so one backup of app_dbs/ holds both data and keys.
builder.Services.AddDataProtection()
    .SetApplicationName("FamilyHub")
    .PersistKeysToDbContext<WebDbContext>();

// HTTP clients for the external systems.
builder.Services.AddHttpClient();
// The glucose API never redirects: a redirect is an error, so the key never goes to another address.
builder.Services.AddHttpClient(DexcomHttpClientFactory.HttpClientName)
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
// Mambeno and the printer: generated clients (services/Mambeno, services/Print), one per call through Func<…> under "Eksterne services".
// The managers give every call its own timeout (RequestTimeoutSeconds), so the HttpClient has none. They never follow a redirect,
// so the key never goes to another address.
builder.Services.AddHttpClient<IMambeno, MambenoClient>(client => client.Timeout = Timeout.InfiniteTimeSpan)
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
// The print server accepts a print job with 202 Accepted (its OpenAPI says 200), and the generated client only takes 200:
// AcceptedAsOkHandler makes 201/202 into 200 in front of the client, which is not edited (infrastructure/Http).
builder.Services.AddTransient<AcceptedAsOkHandler>();
builder.Services.AddHttpClient<IPrint, PrintClient>(client => client.Timeout = Timeout.InfiniteTimeSpan)
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false })
    .AddHttpMessageHandler<AcceptedAsOkHandler>();
builder.Services.AddHttpClient(RecipeBookHttpClientFactory.HttpClientName);
// A recipe photo for the printout: no key, at most RecipeImages.MaxBytes (RecipeBookHttpClientFactory.CreateForImages).
builder.Services.AddHttpClient(RecipeBookHttpClientFactory.ImageHttpClientName);
builder.Services.AddHttpClient(GoogleHttpClientFactory.HttpClientName);
// A school calendar link holds a private key (in the query or, e.g. at Google, in the path) - so no request logging for it.
// The timeout is set per call from SchoolCalendar:RequestTimeoutSeconds (SchoolCalendarService).
builder.Services.AddHttpClient(SchoolCalendarService.HttpClientName, client => client.MaxResponseContentBufferSize = SchoolCalendarService.MaxBytes)
    .RemoveAllLoggers();
// The AI server: an OpenAI-compatible API (locally Ollama), services/OpenAIService. Registered here instead of with the package's
// AddOpenAIService, which validates at start: an empty OpenAI:Url means not set up and must not stop the kitchen screen (the check
// after Build stops the app only for a wrong setup). No HttpClient timeout (the service times every call with OpenAI:TimeoutSeconds),
// no redirects (a key never goes to another address) and no request logging (the query may hold private parameters).
builder.Services.AddOptions<OpenAIOptions>()
    .Bind(builder.Configuration.GetSection(OpenAIOptions.SectionName));
builder.Services.AddHttpClient<IOpenAIService, OpenAIClient>(client => client.Timeout = Timeout.InfiniteTimeSpan)
    .ConfigurePrimaryHttpMessageHandler(services =>
    {
        var options = services.GetRequiredService<IOptions<OpenAIOptions>>().Value;
        return new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            ConnectTimeout = TimeSpan.FromSeconds(options.ConnectTimeoutSeconds),
            MaxConnectionsPerServer = options.MaxConnectionsPerServer,
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate,
        };
    })
    .RemoveAllLoggers();

// app.db (dbcontext.md). Data Source is relative to the app's folder in appsettings and made absolute here.
// Environment variables are expanded, so development can keep it outside OneDrive (%LOCALAPPDATA%).
// A factory, because managers and repositories are singletons (deviation 4). WebDbContext itself is also registered (scoped).
var appDb = new SqliteConnectionStringBuilder(builder.Configuration.GetConnectionString("Default") ?? "Data Source=app_dbs/app.db");
appDb.DataSource = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, Environment.ExpandEnvironmentVariables(appDb.DataSource)));
Directory.CreateDirectory(Path.GetDirectoryName(appDb.DataSource)!);
builder.Services.AddSingleton(new AppDatabaseSettings(appDb.DataSource));
builder.Services.AddDbContextFactory<WebDbContext>(options => options.UseSqlite(appDb.ToString()));

// app_files/ (files.md). AppFiles:Path is relative to the app's folder, like the databases (deviation 13).
var appFiles = AppFilesSettings.From(builder.Configuration, builder.Environment.ContentRootPath);
Directory.CreateDirectory(appFiles.Folder);
builder.Services.AddSingleton(appFiles);

// Repositories
builder.Services.AddSingleton<ILogRepository, LogRepository>();
builder.Services.AddSingleton<ILegacyImportRepository, LegacyImportRepository>();
builder.Services.AddSingleton<IHouseholdRepository, HouseholdRepository>();
builder.Services.AddSingleton<IGoogleAccountRepository, GoogleAccountRepository>();
builder.Services.AddSingleton<ICalendarPreferenceRepository, CalendarPreferenceRepository>();
builder.Services.AddSingleton<ICalendarSnapshotRepository, CalendarSnapshotRepository>();
builder.Services.AddSingleton<ISchoolScheduleRepository, SchoolScheduleRepository>();
builder.Services.AddSingleton<ISchoolCalendarCacheRepository, SchoolCalendarCacheRepository>();
builder.Services.AddSingleton<IRecipeBookSnapshotRepository, RecipeBookSnapshotRepository>();
builder.Services.AddSingleton<IDinnerRepository, DinnerRepository>();
builder.Services.AddSingleton<IFixedItemRepository, FixedItemRepository>();
builder.Services.AddSingleton<IGroceryRuleRepository, GroceryRuleRepository>();
builder.Services.AddSingleton<IShoppingMarkRepository, ShoppingMarkRepository>();
builder.Services.AddSingleton<IGlucosePreferenceRepository, GlucosePreferenceRepository>();
builder.Services.AddSingleton<IFamilyListRepository, FamilyListRepository>();
builder.Services.AddSingleton<IGlucoseDeviceRepository, GlucoseDeviceRepository>();
builder.Services.AddSingleton<IMealPlanPreferenceRepository, MealPlanPreferenceRepository>();
builder.Services.AddSingleton<IMambenoIngredientSnapshotRepository, MambenoIngredientSnapshotRepository>();
builder.Services.AddSingleton<IMealPlanAiPreferenceRepository, MealPlanAiPreferenceRepository>();
builder.Services.AddSingleton<IGlucoseClaimProfileRepository, GlucoseClaimProfileRepository>();
builder.Services.AddSingleton<IGlucoseClaimRepository, GlucoseClaimRepository>();
builder.Services.AddSingleton<IGlucoseClaimFileRepository, GlucoseClaimFileRepository>();

// Import of the old data from before app.db (infrastructure/LegacyData). The imports run in this order: the keys first.
builder.Services.AddSingleton<LegacyDataFolder>();
builder.Services.AddSingleton<ILegacyDataImport, DataProtectionKeysImport>();
builder.Services.AddSingleton<ILegacyDataImport, HouseholdImport>();
builder.Services.AddSingleton<ILegacyDataImport, GoogleAccountsImport>();
builder.Services.AddSingleton<ILegacyDataImport, CalendarPreferencesImport>();
builder.Services.AddSingleton<ILegacyDataImport, CalendarSnapshotImport>();
builder.Services.AddSingleton<ILegacyDataImport, SchoolSchedulesImport>();
builder.Services.AddSingleton<ILegacyDataImport, SchoolCalendarCachesImport>();
builder.Services.AddSingleton<ILegacyDataImport, RecipeBookSnapshotImport>();
builder.Services.AddSingleton<ILegacyDataImport, DinnersImport>();
builder.Services.AddSingleton<ILegacyDataImport, FixedItemsImport>();
builder.Services.AddSingleton<ILegacyDataImport, GroceryRulesImport>();
builder.Services.AddSingleton<ILegacyDataImport, ShoppingMarksImport>();
builder.Services.AddSingleton<ILegacyDataImport, GlucosePreferencesImport>();
builder.Services.AddSingleton<LegacyDataImporter>();

// Managers
builder.Services.AddSingleton<IHouseholdManager, HouseholdManager>();
builder.Services.AddSingleton<ICalendarManager, CalendarManager>();
builder.Services.AddSingleton<ISchoolScheduleManager, SchoolScheduleManager>();
builder.Services.AddSingleton<ISchoolCalendarManager, SchoolCalendarManager>();
builder.Services.AddSingleton<IRecipeManager, RecipeManager>();
builder.Services.AddSingleton<IMealPlanManager, MealPlanManager>();
builder.Services.AddSingleton<IShoppingListManager, ShoppingListManager>();
builder.Services.AddSingleton<IPrintJobManager, PrintJobManager>();
builder.Services.AddSingleton<IGlucoseManager, GlucoseManager>();
builder.Services.AddSingleton<IFamilyListManager, FamilyListManager>();
builder.Services.AddSingleton<IGlucoseDeviceManager, GlucoseDeviceManager>();
builder.Services.AddSingleton<IMealPlanAiManager, MealPlanAiManager>();
builder.Services.AddSingleton<IGlucoseClaimManager, GlucoseClaimManager>();

// Eksterne services
builder.Services.AddSingleton<IGoogleConfigurationProvider, GoogleConfigurationProvider>();
builder.Services.AddSingleton<GoogleHttpClientFactory>();
builder.Services.AddSingleton<IGoogleService, GoogleService>();
builder.Services.AddSingleton<ISchoolCalendarService, SchoolCalendarService>();
builder.Services.AddSingleton<IRecipeBookConfigurationProvider, RecipeBookConfigurationProvider>();
builder.Services.AddSingleton<RecipeBookHttpClientFactory>();
builder.Services.AddSingleton<IRecipeBookService, RecipeBookService>();
// A Mambeno or print client needs a valid address when it is created, and both may be without one: the managers create one per
// call once they know it is set up (MambenoSetup, PrintSetup). The clients themselves are registered with AddHttpClient above.
builder.Services.AddSingleton<Func<IMambeno>>(services => () => services.GetRequiredService<IMambeno>());
builder.Services.AddSingleton<Func<IPrint>>(services => () => services.GetRequiredService<IPrint>());
// The AI service checks its settings in its constructor and throws when OpenAI is not set up, so MealPlanAiManager creates one per
// call through Func<…> once MealPlanAiSetup says it is set up (registered with AddHttpClient above).
builder.Services.AddSingleton<Func<IOpenAIService>>(services => () => services.GetRequiredService<IOpenAIService>());
builder.Services.AddSingleton<IDexcomConfigurationProvider, DexcomConfigurationProvider>();
builder.Services.AddSingleton<DexcomHttpClientFactory>();
builder.Services.AddSingleton<IDexcomService, DexcomService>();
// Rubin Medical's claim form, filled in a browser without a screen (Playwright), and sent only when the family has said so (services/ClaimForm).
builder.Services.AddSingleton<IClaimFormService, ClaimFormService>();

// The screen's own UI services: one per screen (Blazor circuit).
builder.Services.AddScoped<IToastService, ToastService>();
builder.Services.AddScoped<DeviceService>();
builder.Services.AddScoped<KeyboardService>();
builder.Services.AddScoped<DialogService>();
builder.Services.AddScoped<SensorClaimToasts>();

// Workers
builder.Services.AddHostedService<LogCleanupWorker>();
builder.Services.AddHostedService<PrintJobWorker>();
builder.Services.AddHostedService<CalendarSyncWorker>();
builder.Services.AddHostedService<RecipeSyncWorker>();
builder.Services.AddHostedService<IngredientSyncWorker>();
builder.Services.AddHostedService<GlucoseSyncWorker>();
builder.Services.AddHostedService<SchoolCalendarSyncWorker>();
builder.Services.AddHostedService<MealPlanAiWorker>();
builder.Services.AddHostedService<GlucoseClaimWorker>();

var app = builder.Build();

// A wrong address is a mistake in the setup, so the app stops at start with the key's name (an empty key is fine: not set up).
// The recipe book always has an address; Mambeno, the printer, the glucose API and the AI server may be empty.
if (!RecipeBookSettings.TryGetBaseUri(app.Configuration[$"{RecipeBookConfigurationProvider.Section}:BaseUrl"], out _))
{
    throw new InvalidOperationException($"{RecipeBookConfigurationProvider.Section}:BaseUrl skal være en http(s)-adresse, fx https://opskriftsbog.ramskov.pro/api/v1.");
}
var mambenoBaseUrl = app.Configuration[$"{MambenoSetup.Section}:BaseUrl"];
if (!string.IsNullOrWhiteSpace(mambenoBaseUrl) && !MambenoSetup.TryGetBaseUri(mambenoBaseUrl, out _))
{
    throw new InvalidOperationException($"{MambenoSetup.Section}:BaseUrl skal være tom eller en http(s)-adresse, fx https://mambeno.appcore.cc.");
}
var printBaseUrl = app.Configuration[$"{PrintSetup.Section}:BaseUrl"];
if (!string.IsNullOrWhiteSpace(printBaseUrl) && !PrintSetup.TryGetBaseUri(printBaseUrl, out _))
{
    throw new InvalidOperationException($"{PrintSetup.Section}:BaseUrl skal være tom eller en http(s)-adresse, fx https://print.appcore.cc.");
}
if (!PrintSetup.TryParsePrinterId(app.Configuration[$"{PrintSetup.Section}:PrinterId"], out _))
{
    throw new InvalidOperationException($"{PrintSetup.Section}:PrinterId skal være tom eller et GUID (printerens id på printserveren).");
}
var dexcomBaseUrl = app.Configuration[$"{DexcomConfigurationProvider.Section}:BaseUrl"];
if (!string.IsNullOrWhiteSpace(dexcomBaseUrl) && !DexcomSettings.TryGetBaseUri(dexcomBaseUrl, out _))
{
    throw new InvalidOperationException($"{DexcomConfigurationProvider.Section}:BaseUrl skal være tom eller en http(s)-adresse, fx https://dexcom-v2.appcore.cc.");
}
// The AI server's own rules (OpenAIOptions.IsValid), only when it is set up. The service checks them again when it is created.
var openAI = app.Services.GetRequiredService<IOptions<OpenAIOptions>>().Value;
if (!string.IsNullOrWhiteSpace(openAI.Url) && !OpenAIOptions.IsValid(openAI))
{
    throw new InvalidOperationException(
        $"{OpenAIOptions.SectionName}:Url skal være tom eller en http(s)-adresse med API'ets sti, fx http://ai-server:11434/v1, " +
        $"og {OpenAIOptions.SectionName}:Model skal være sat. En nøgle i {OpenAIOptions.SectionName}:ApiKey kræver https " +
        $"(eller {OpenAIOptions.SectionName}:AllowInsecureHttpWithApiKey). Se services/OpenAIService/Documents/Configuration.md.");
}

// A wrong master PIN only switches "Glemt koden?" off: a typo in .env must not stop the kitchen screen. Never the value in the log.
var masterPin = app.Configuration[FamilyListManager.MasterPinKey];
if (!string.IsNullOrWhiteSpace(masterPin) && !FamilyListRules.IsValidMasterPin(masterPin.Trim()))
{
    app.Logger.LogWarning("{Key} must be 4 to 8 digits. \"Glemt koden?\" on the lists cannot be used until it is", FamilyListManager.MasterPinKey);
}

// app.db: migrations, start data, the old data and the household, before anything uses the database or DataProtection.
await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<WebDbContext>();
    await dbContext.Database.MigrateAsync();
    await DataSeeder.SeedAsync(dbContext);
    await scope.ServiceProvider.GetRequiredService<LegacyDataImporter>().RunAsync();

    // The household, the calendar, the school, the recipe book, the meal plan's settings and its AI settings, the copy of Mambeno's
    // ingredient list (the staples), the glucose settings and the sensors and infusion sets are read once here, so every screen has
    // them from the first request.
    await scope.ServiceProvider.GetRequiredService<IHouseholdManager>().LoadAsync();
    await scope.ServiceProvider.GetRequiredService<ICalendarManager>().LoadAsync();
    await scope.ServiceProvider.GetRequiredService<ISchoolScheduleManager>().LoadAsync();
    await scope.ServiceProvider.GetRequiredService<ISchoolCalendarManager>().LoadAsync();
    await scope.ServiceProvider.GetRequiredService<IRecipeManager>().LoadAsync();
    await scope.ServiceProvider.GetRequiredService<IMealPlanManager>().LoadAsync();
    await scope.ServiceProvider.GetRequiredService<IMealPlanAiManager>().LoadAsync();
    await scope.ServiceProvider.GetRequiredService<IShoppingListManager>().LoadAsync();
    await scope.ServiceProvider.GetRequiredService<IGlucoseManager>().LoadAsync();
    await scope.ServiceProvider.GetRequiredService<IGlucoseDeviceManager>().LoadAsync();
    await scope.ServiceProvider.GetRequiredService<IGlucoseClaimManager>().LoadAsync();
}

// The error page (/Error) in all environments. GlobalExceptionHandler logs, so the middleware must not log a second time.
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    ExceptionHandlingPath = "/Error",
    CreateScopeForErrors = true,
    SuppressDiagnosticsCallback = _ => true
});

// Empty 4xx/5xx responses show the status page.
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseHttpsRedirection();
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new("da-DK"),
    SupportedCultures = [danish],
    SupportedUICultures = [danish],
});
app.UseRouting();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

// Makes Program visible to the integration tests (WebApplicationFactory<Program>).
public partial class Program;
