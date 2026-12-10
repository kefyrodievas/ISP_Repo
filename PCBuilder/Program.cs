using MySqlConnector;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using PCBuilder.Authentication;
using PCBuilder.Database;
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

var efConnectionString = new MySqlConnectionStringBuilder(connectionString)
{
    AllowUserVariables = true,
    UseAffectedRows = false
}.ConnectionString;

var efDataSource = new MySqlDataSourceBuilder(efConnectionString).Build();

var serverVersion = new MySqlServerVersion(new Version(8, 0, 0));

builder.Services.AddDbContext<OrdersDbContext>(options =>
    options.UseMySql(efDataSource, serverVersion));

builder.Services.AddDbContext<PcBuilderContext>(options =>
    options.UseMySql(efDataSource, serverVersion));

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IAccountsService, AccountsService>();
builder.Services.AddScoped<ValidateAccountCookieEvents>();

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