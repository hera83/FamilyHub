using System.Globalization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using web.BgWorkers;
using web.Components;
using web.Components.Ui;
using web.Data.MealPlan;
using web.Infrastructure.Configuration;
using web.Infrastructure.Storage;
using web.Infrastructure.Time;
using web.Managers.Calendars;
using web.Managers.Glucose;
using web.Managers.Households;
using web.Managers.MealPlans;
using web.Managers.PrintJobs;
using web.Managers.Recipes;
using web.Managers.SchoolCalendars;
using web.Managers.SchoolSchedules;
using web.Managers.ShoppingLists;
using web.Services.Dexcom;
using web.Services.Google;
using web.Services.Mambeno;
using web.Services.Print;
using web.Services.RecipeBook;

// Danish everywhere: dates, numbers (decimal comma) and week numbers.
var danish = CultureInfo.GetCultureInfo("da-DK");
CultureInfo.DefaultThreadCurrentCulture = danish;
CultureInfo.DefaultThreadCurrentUICulture = danish;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options => options.DetailedErrors = builder.Environment.IsDevelopment());
builder.Services.AddHealthChecks();

// App-wide settings: the household's time zone and the defaults for new screens.
builder.Services.AddOptions<FamilyHubOptions>()
    .Bind(builder.Configuration.GetSection(FamilyHubOptions.SectionName))
    .ValidateDataAnnotations()
    .Validate(o => TimeZoneResolver.TryFind(o.TimeZone, out _), "FamilyHub:TimeZone er ikke en kendt tidszone (brug fx 'Europe/Copenhagen').")
    .ValidateOnStart();

// The external systems. An empty address or key = not set up (except the recipe book, which always has an address).
builder.Services.AddOptions<PrintApiOptions>()
    .Bind(builder.Configuration.GetSection(PrintApiOptions.SectionName))
    .Validate(o => string.IsNullOrWhiteSpace(o.BaseUrl) || o.TryGetBaseUri(out _),
        $"{PrintApiOptions.SectionName}:BaseUrl skal være tom eller en http(s)-adresse, fx http://homelab.local:8080.")
    .ValidateOnStart();
builder.Services.AddOptions<DexcomOptions>()
    .Bind(builder.Configuration.GetSection(DexcomOptions.SectionName))
    .Validate(o => string.IsNullOrWhiteSpace(o.BaseUrl) || o.TryGetBaseUri(out _),
        $"{DexcomOptions.SectionName}:BaseUrl skal være tom eller en http(s)-adresse, fx https://dexcom.appcore.cc.")
    .ValidateOnStart();
builder.Services.AddOptions<MambenoOptions>()
    .Bind(builder.Configuration.GetSection(MambenoOptions.SectionName))
    .Validate(o => string.IsNullOrWhiteSpace(o.BaseUrl) || o.TryGetBaseUri(out _),
        $"{MambenoOptions.SectionName}:BaseUrl skal være tom eller en http(s)-adresse, fx https://mambeno.appcore.cc.")
    .ValidateOnStart();
builder.Services.AddOptions<RecipeApiOptions>()
    .Bind(builder.Configuration.GetSection(RecipeApiOptions.SectionName))
    .Validate(o => o.TryGetBaseUri(out _),
        $"{RecipeApiOptions.SectionName}:BaseUrl skal være en http(s)-adresse, fx https://opskriftsbog.ramskov.pro/api/v1.")
    .ValidateOnStart();

// Clock and data folder.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IAppDataPaths, AppDataPaths>();
builder.Services.AddSingleton<IHubClock, HubClock>();

// ASP.NET's keys (they protect the Google sign-in) live with the rest of the data, so they survive restarts.
builder.Services.AddDataProtection().SetApplicationName("FamilyHub");
builder.Services.AddOptions<KeyManagementOptions>()
    .Configure<IAppDataPaths, ILoggerFactory>((options, paths, loggers) =>
        options.XmlRepository = new FileSystemXmlRepository(new DirectoryInfo(paths.GetDirectory("keys")), loggers));

// HTTP clients for the external systems.
builder.Services.AddHttpClient(PrintApiClient.HttpClientName);
builder.Services.AddHttpClient(DexcomService.HttpClientName);
builder.Services.AddHttpClient(MambenoService.HttpClientName);
builder.Services.AddHttpClient(RecipeApiClient.HttpClientName);
builder.Services.AddHttpClient(RecipePrinter.HttpClientName);
builder.Services.AddHttpClient(GoogleOAuthClient.HttpClientName, http => http.Timeout = TimeSpan.FromSeconds(30));
// A school calendar link holds a private key (in the query or, e.g. at Google, in the path) - so no request logging for it.
builder.Services.AddHttpClient(ScheduleFeedService.HttpClientName, client =>
    {
        client.Timeout = TimeSpan.FromSeconds(30);
        client.MaxResponseContentBufferSize = ScheduleFeedService.MaxBytes;
    })
    .RemoveAllLoggers();

// The meal plan: SQLite in the data folder (madplan/madplan.db).
builder.Services.AddDbContextFactory<MealPlanDbContext>((provider, options) => options.UseSqlite(
    new SqliteConnectionStringBuilder { DataSource = provider.GetRequiredService<IAppDataPaths>().GetFilePath("madplan/madplan.db") }.ToString()));

// Managers
builder.Services.AddSingleton<IHouseholdService, HouseholdService>();
builder.Services.AddSingleton<CalendarService>();
builder.Services.AddSingleton<SchoolScheduleService>();
builder.Services.AddSingleton<ScheduleFeedService>();
builder.Services.AddSingleton<RecipeService>();
builder.Services.AddSingleton<MealPlanService>();
builder.Services.AddSingleton<ShoppingListService>();
builder.Services.AddSingleton<PrintService>();
builder.Services.AddSingleton<RecipePrinter>();
builder.Services.AddSingleton<ShoppingListPrinter>();
builder.Services.AddSingleton<GlucoseMonitor>();

// Eksterne services
builder.Services.AddSingleton<PrintApiClient>();
builder.Services.AddSingleton<IDexcomService, DexcomService>();
builder.Services.AddSingleton<IMambenoService, MambenoService>();
builder.Services.AddSingleton<RecipeApiClient>();
builder.Services.AddSingleton<GoogleCredentialsProvider>();
builder.Services.AddSingleton<GoogleOAuthClient>();
builder.Services.AddSingleton<GoogleCalendarApi>();

// The screen's own UI services: one per screen (Blazor circuit).
builder.Services.AddScoped<IToastService, ToastService>();
builder.Services.AddScoped<DeviceService>();
builder.Services.AddScoped<KeyboardService>();
builder.Services.AddScoped<DialogService>();

// Workers
builder.Services.AddHostedService<PrintJobWorker>();
builder.Services.AddHostedService<CalendarSyncWorker>();
builder.Services.AddHostedService<RecipeSyncWorker>();
builder.Services.AddHostedService<GlucoseSyncWorker>();
builder.Services.AddHostedService<ScheduleFeedWorker>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new("da-DK"),
    SupportedCultures = [danish],
    SupportedUICultures = [danish],
});
app.UseAntiforgery();

app.MapStaticAssets();
app.MapHealthChecks("/health");

// Public privacy policy required by Google's OAuth consent screen. Plain HTML (not Blazor), so it can be read
// without JavaScript. Intentionally not linked from the app.
app.MapGet("/privacypolicy", (IWebHostEnvironment env) =>
    Results.Stream(env.WebRootFileProvider.GetFileInfo("privacypolicy.html").CreateReadStream(), "text/html; charset=utf-8"));
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

// Makes Program visible to the integration tests (WebApplicationFactory<Program>).
public partial class Program;
