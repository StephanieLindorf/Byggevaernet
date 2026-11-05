using Byggevaernet.Shared.Brugerkonto;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Json;

namespace Byggevaernet.Tests.Brugerkonto;

public class LogUdTests
{
    [Fact]
    public async Task US_1_4_Kriterie1_LogUdFjernerSessionen()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });

        var opretResponse = await client.PostAsJsonAsync(
            "/api/brugerkonto/opret",
            new OpretBrugerkontoRequest
            {
                Email = "bruger@example.com",
                Adgangskode = "Sikker1!",
                GentagAdgangskode = "Sikker1!"
            });
        Assert.Equal(HttpStatusCode.Created, opretResponse.StatusCode);

        var loginResponse = await client.PostAsJsonAsync(
            "/api/brugerkonto/login",
            new LogIndRequest
            {
                Email = "bruger@example.com",
                Adgangskode = "Sikker1!"
            });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var sessionResponse = await client.GetAsync("/api/brugerkonto/session");
        Assert.Equal(HttpStatusCode.OK, sessionResponse.StatusCode);

        var logoutResponse = await client.PostAsync("/api/brugerkonto/logout", content: null);
        var sessionAfterLogout = await client.GetAsync("/api/brugerkonto/session");

        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, sessionAfterLogout.StatusCode);
    }

    [Fact]
    public async Task LogUd_KraeverLogin()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = factory.CreateClient();

        var response = await client.PostAsync("/api/brugerkonto/logout", content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
