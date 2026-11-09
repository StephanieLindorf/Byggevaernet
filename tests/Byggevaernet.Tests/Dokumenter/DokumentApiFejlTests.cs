using System.Net;
using Byggevaernet.Client.Api;
using Refit;

namespace Byggevaernet.Tests.Dokumenter;

public class DokumentApiFejlTests
{
    [Fact]
    public async Task HentFejlbeskeder_LaeserFejlFraDokumentFejlResponse()
    {
        const string standardbesked = "Standardbesked.";
        var exception = await OpretApiExceptionAsync(
            """{"fejlbeskeder":["Filen er ikke en gyldig PDF."]}""");

        var fejlbeskeder = DokumentApiFejl.HentFejlbeskeder(exception, standardbesked);

        Assert.Equal(["Filen er ikke en gyldig PDF."], fejlbeskeder);
    }

    [Theory]
    [InlineData("""{"title":"Bad Request","status":400,"errors":{"fil":["Required"]}}""")]
    [InlineData("{ ikke gyldig JSON")]
    public async Task HentFejlbeskeder_BrugerStandardbeskedUdenLaesbareFejl(string indhold)
    {
        const string standardbesked = "Standardbesked.";
        var exception = await OpretApiExceptionAsync(indhold);

        var fejlbeskeder = DokumentApiFejl.HentFejlbeskeder(exception, standardbesked);

        Assert.Equal([standardbesked], fejlbeskeder);
    }

    private static async Task<ApiException> OpretApiExceptionAsync(string indhold)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "https://localhost/api/dokumenter");
        using var response = new HttpResponseMessage(HttpStatusCode.BadRequest);
        response.Content = new StringContent(indhold);

        return await ApiException.Create(
            request,
            HttpMethod.Post,
            response,
            new RefitSettings());
    }
}
