using Byggevaernet.Client;
using Byggevaernet.Client.Api;
using System.Globalization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Radzen;
using Refit;
using Byggevaernet.Client.Overblik;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
var danskKultur = CultureInfo.GetCultureInfo("da-DK");
CultureInfo.DefaultThreadCurrentCulture = danskKultur;
CultureInfo.DefaultThreadCurrentUICulture = danskKultur;
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddTransient<CookieHandler>();
builder.Services
    .AddRefitGeneratedClient<IBrugerkontoApi>(RefitIndstillinger.Opret())
    .ConfigureHttpClient(client => client.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress))
    .AddHttpMessageHandler<CookieHandler>();
builder.Services
    .AddRefitGeneratedClient<IDokumentApi>(RefitIndstillinger.Opret())
    .ConfigureHttpClient(client => client.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress))
    .AddHttpMessageHandler<CookieHandler>();
builder.Services.AddSingleton<DisclaimerTilstand>();
builder.Services.AddRadzenComponents();

await builder.Build().RunAsync();
