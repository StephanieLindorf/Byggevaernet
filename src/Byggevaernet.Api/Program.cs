using Byggevaernet.Api.Data;
using Byggevaernet.Api.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using Byggevaernet.Api.Analyser.Koe;
using Byggevaernet.Api.Analyser.Sprogmodel;
using Byggevaernet.Api.Brugerkonto;
using Byggevaernet.Api.Dokumenter;
using Byggevaernet.Api.Dokumenter.Pdf;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ByggevaernetDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("Byggevaernet")
        ?? throw new InvalidOperationException("Forbindelsesstrengen 'Byggevaernet' mangler.")));

builder.Services
    .AddIdentity<Bruger, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<ByggevaernetDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<DanskIdentityErrorDescriber>();

builder.Services.AddScoped<BrugerkontoService>();
builder.Services.AddSingleton<PdfDokumentBehandler>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<DokumentService>();
builder.Services.AddSingleton<AnalyseKoe>();
builder.Services.AddHttpClient<IDokumentAnalysator, OllamaDokumentAnalysator>();

builder.Services.AddHostedService<AnalyseBaggrundstjeneste>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
    options.SlidingExpiration = true;
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

builder.Services.AddControllers(options =>
    options.Filters.Add(new AuthorizeFilter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseWebAssemblyDebugging();
}

app.UseHttpsRedirection();

app.UseBlazorFrameworkFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program;