
using MySqlConnector;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Authentication;
using PCBuilder.Data;
using PCBuilder.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.EventsType = typeof(ValidateAccountCookieEvents);
    });
builder.Services.AddAuthorization();

var connectionString = builder.Configuration.GetConnectionString("PCBuilder")
    ?? throw new InvalidOperationException(
        "Configure the ConnectionStrings:PCBuilder connection string.");
builder.Services.AddSingleton(
    new MySqlDataSourceBuilder(connectionString).Build());
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IAccountsService, AccountsService>();
builder.Services.AddScoped<ValidateAccountCookieEvents>();
builder.Services.AddScoped<IOrdersService, OrdersService>();

// EF Core (Pomelo) needs its own data source with these two options;
// otherwise it picks up the shared one registered above and refuses it.
var efDataSource = new MySqlDataSourceBuilder(
    new MySqlConnectionStringBuilder(connectionString)
    {
        AllowUserVariables = true,
        UseAffectedRows = false
    }.ConnectionString).Build();
builder.Services.AddDbContext<PcBuilderContext>(options =>
    options.UseMySql(efDataSource, new MySqlServerVersion(new Version(8, 0, 0))));

builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactFrontend", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:5173",
                "http://127.0.0.1:5173"
            )
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseRouting();

app.UseCors("ReactFrontend");

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
