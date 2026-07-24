using ClientService.Application;
using ClientService.Infrastructure;
using ClientService.Infrastructure.Insights;
using ClientService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Active les routes REST definies dans les controllers.
builder.Services.AddControllers();
// Envoie la telemetrie de cette API vers Azure Application Insights.
builder.Services.AddApplicationInsightsTelemetry();
// Autorise les deux interfaces Next.js locales a appeler cette API.
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy
        .WithOrigins("http://localhost:3000", "http://localhost:3001")
        .AllowAnyHeader()
        .AllowAnyMethod());
});

// Configure la base SQLite qui appartient uniquement au service Client.
builder.Services.AddDbContext<ClientDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("ClientDb")));

// Configure la lecture et l'ecriture des evenements Application Insights.
builder.Services.Configure<InsightsQueryOptions>(builder.Configuration.GetSection("InsightsQuery"));
builder.Services.AddHttpClient<IInsightsReader, ApplicationInsightsReader>();
builder.Services.AddScoped<IInsightsEventWriter, ApplicationInsightsEventWriter>();

builder.Services.AddScoped<IClientRepository, ClientRepository>();
builder.Services.AddScoped<IShoppingListRepository, ShoppingListRepository>();
builder.Services.AddScoped<ClientShoppingService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    // Cree la base locale au premier lancement si elle n'existe pas encore.
    var db = scope.ServiceProvider.GetRequiredService<ClientDbContext>();
    db.Database.EnsureCreated();
}

app.UseHttpsRedirection();
app.UseCors();
// Rend les endpoints des controllers accessibles par HTTP.
app.MapControllers();
app.Run();
