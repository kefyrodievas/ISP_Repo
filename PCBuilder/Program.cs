using MySqlConnector;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc;
using PCBuilder.Controllers;
using PCBuilder.Data;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    WebRootPath = "Other/wwwroot"
});

builder.Services.AddControllersWithViews();
builder.Services.AddScoped<ShipmentsController>();
builder.Services.AddScoped<OrdersController>();
builder.Services.Configure<RazorViewEngineOptions>(options =>
{
    options.ViewLocationFormats.Add("/Other/RazorViews/{1}/{0}.cshtml");
    options.ViewLocationFormats.Add("/Other/RazorViews/Shared/{0}.cshtml");
});
builder.Services.AddHttpClient();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<PCBuilder.Services.CartService>();
builder.Services.AddHttpClient("SerpApi", client => client.Timeout = TimeSpan.FromSeconds(8))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
    .RemoveAllLoggers();
builder.Services.AddSingleton<PCBuilder.Services.ExternalReviewsApi>();
builder.Services.AddScoped<PCBuilder.Controllers.RatingController>();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Title = context.ProblemDetails.Title switch
        {
            "Bad Request" => "Neteisinga užklausa",
            "Unauthorized" => "Prisijunkite iš naujo",
            "Forbidden" => "Veiksmas negalimas",
            "Not Found" => "Nerasta",
            "Conflict" => "Konfliktas",
            "Internal Server Error" => "Serverio klaida",
            var title => title
        };
    };
});
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var problemDetails = new ValidationProblemDetails(context.ModelState)
        {
            Title = "Neteisingi duomenys",
            Status = StatusCodes.Status400BadRequest
        };
        foreach (var key in problemDetails.Errors.Keys.ToArray())
        {
            problemDetails.Errors[key] = ["Patikrinkite įvestus duomenis."];
        }

        return new BadRequestObjectResult(problemDetails);
    };
});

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
        options.EventsType = typeof(AuthenticationController.ValidateAccountCookieEvents);
    });

builder.Services.AddAuthorization();

var connectionString = builder.Configuration.GetConnectionString("PCBuilder")
    ?? throw new InvalidOperationException(
        "Configure the ConnectionStrings:PCBuilder connection string.");

var efConnectionString = new MySqlConnectionStringBuilder(connectionString)
{
    AllowUserVariables = true,
    UseAffectedRows = false
}.ConnectionString;

var efDataSource = new MySqlDataSourceBuilder(efConnectionString).Build();

var serverVersion = new MySqlServerVersion(new Version(8, 0, 0));

builder.Services.AddDbContext<PcBuilderContext>(options =>
    options.UseMySql(efDataSource, serverVersion));

builder.Services.AddScoped<AuthenticationController.ValidateAccountCookieEvents>();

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

app.UseStaticFiles();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();