using System.ClientModel;
using MudBlazor.Services;
using OpenAI;
using OpenAI.Chat;
using SalesPitch.WebApp.Components;
using SalesPitch.WebApp.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Add MudBlazor services
builder.Services.AddMudServices();

// Add the OpenAI chat client
var openAI = builder.Configuration.GetSection("OpenAIServiceOptions");
var apiKey = openAI["ApiKey"] ?? throw new InvalidOperationException("OpenAI API key not configured");
builder.Services.AddSingleton(new ChatClient(
    openAI["Model"] ?? "gpt-6-luna",
    new ApiKeyCredential(apiKey),
    new OpenAIClientOptions { OrganizationId = openAI["Organization"] }));

// Add application services
builder.Services.AddScoped<ISalesPitchService, SalesPitchService>();
builder.Services.AddSingleton<ThemeService>();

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