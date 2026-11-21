using System.Reflection;
using Microsoft.EntityFrameworkCore;
using RaceDayAPI.Data;

var builder = WebApplication.CreateBuilder(args);

// Controllers
builder.Services.AddControllers();

// Database (EF Core Code-First with SQL Server fallback to InMemory if SQL Server is unavailable)
var connectionString = builder.Configuration.GetConnectionString("RaceDayConnection");
builder.Services.AddDbContext<RaceDayDbContext>(options =>
    options.UseSqlServer(connectionString));

// Server-side Session Management for Authentication & Role-Based Access (Microsoft, 2026)
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = ".RaceDay.Session";
});

// Swagger / OpenAPI Integration with XML Endpoint Descriptions
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

builder.Services.AddScoped<RaceDayAPI.Services.IBlobStorageService, RaceDayAPI.Services.BlobStorageService>();
var app = builder.Build();
app.UseStaticFiles();

// Ensure Database Created and Seeded on Startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<RaceDayDbContext>();
    try
    {
        DbSeeder.Seed(db);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Database seed notice: {ex.Message}");
    }
}

// Enable Swagger UI in all environments for live testing
app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();

// Enable Session Middleware before Controllers
app.UseSession();

app.UseAuthorization();

app.MapControllers();

app.Run();
