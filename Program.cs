using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL; // Dodanie sterownika postgresql
using TestApp.Models; // dodanie dostêpu do AppDbContext
using TestApp.Services;
using TestApp.Components;

var builder = WebApplication.CreateBuilder(args);

// --- Rejestracja serwisu bazy danych postgresql ---
// Pobranie ci¹gu po³¹czenia z appsettings.json
var connectionString = builder.Configuration.GetConnectionString("PostgreConnection")
    ?? throw new InvalidOperationException("Ci¹g po³¹czenia 'PostgreConnection' nie zosta³ znaleziony w appsettings.json");

// --- Rejestracja AppDbContext i konfiguracja go do u¿ycia PostgreSQL (Npgsql) ---
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
// ----------------------------------------------------------------------

// ---  Rejestracja Serwisu Kryptograficznego (TERAZ GCP KMS) ---
builder.Services.AddScoped<ICryptographyService, GcpKmsService>();
// -----------------------------------------------------

// --- Rejestracja UserService (Orkiestratora) ---
builder.Services.AddScoped<UserService>();
// ---------------------------------------------------------

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();


app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
