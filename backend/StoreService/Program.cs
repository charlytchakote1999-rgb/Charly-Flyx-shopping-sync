using Microsoft.EntityFrameworkCore;
using StoreService.Application;
using StoreService.Infrastructure.Insights;
using StoreService.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Active les controllers REST et la telemetrie Azure de l'API Magasin.
builder.Services.AddControllers();
builder.Services.AddApplicationInsightsTelemetry();
// Autorise les deux portails web locaux.
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy
        .WithOrigins("http://localhost:3000", "http://localhost:3001")
        .AllowAnyHeader()
        .AllowAnyMethod());
});

    // Configure la base SQLite propre au Magasin, distincte de celle du Client.
builder.Services.AddDbContext<StoreDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("StoreDb")));

builder.Services.Configure<InsightsQueryOptions>(builder.Configuration.GetSection("InsightsQuery"));
builder.Services.AddHttpClient<IInsightsReader, ApplicationInsightsReader>();
builder.Services.AddScoped<IInsightsEventWriter, ApplicationInsightsEventWriter>();

builder.Services.AddScoped<IStoreRepository, StoreRepository>();
builder.Services.AddScoped<IProcessedTransactionRepository, ProcessedTransactionRepository>();
builder.Services.AddScoped<StoreProcessingService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    // Cree la base Magasin si elle n'existe pas encore.
    var db = scope.ServiceProvider.GetRequiredService<StoreDbContext>();
    db.Database.EnsureCreated();
}

app.UseHttpsRedirection();
app.UseCors();
// Publie les routes de l'API Magasin.
app.MapControllers();
app.Run();
