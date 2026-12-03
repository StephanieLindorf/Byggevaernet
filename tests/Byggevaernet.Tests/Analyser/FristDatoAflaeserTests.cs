using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Api.Analyser.Efterbehandling;
using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Tests.Analyser;

public sealed class FristDatoAflaeserTests
{
    public static IEnumerable<object[]> GodkendteFormater =>
[
    ["5. marts 2027", 5, 3, 2027],
        ["05/3-2027", 5, 3, 2027],
        ["05-03-2027", 5, 3, 2027],
        ["05.03.2027", 5, 3, 2027],
        ["5/3-2027", 5, 3, 2027],
        ["15/11-2027", 15, 11, 2027],
        ["15. november 2027", 15, 11, 2027]
];

    [Theory]
    [MemberData(nameof(GodkendteFormater))]
    public void ADR_0003_AflaeserDatoIDeFireGodkendteFormater(
        string citat,
        int dag,
        int maaned,
        int aar)
    {
        var resultat = FristDatoAflaeser.Aflaes(
            citat,
            Fristtype.Absolut,
            null);

        Assert.Equal(new DateOnly(aar, maaned, dag), resultat.Dato);
        Assert.Null(resultat.Aarsag);
    }

    public static IEnumerable<object[]> Maanedsnavne =>
    [
        ["januar", 1],
        ["Januar", 1],
        ["februar", 2],
        ["Februar", 2],
        ["marts", 3],
        ["Marts", 3],
        ["april", 4],
        ["April", 4],
        ["maj", 5],
        ["Maj", 5],
        ["juni", 6],
        ["Juni", 6],
        ["juli", 7],
        ["Juli", 7],
        ["august", 8],
        ["August", 8],
        ["september", 9],
        ["September", 9],
        ["oktober", 10],
        ["Oktober", 10],
        ["november", 11],
        ["November", 11],
        ["december", 12],
        ["December", 12]
    ];

    [Theory]
    [MemberData(nameof(Maanedsnavne))]
    public void ADR_0003_AflaeserDatoMedDenUgedagBogstavOgAlleTolvMaaneder(
        string maanedsnavn,
        int maaned)
    {
        var resultat = FristDatoAflaeser.Aflaes(
            $"senest den tirsdag 5. {maanedsnavn} 2027",
            Fristtype.Absolut,
            null);

        Assert.Equal(new DateOnly(2027, maaned, 5), resultat.Dato);
        Assert.Null(resultat.Aarsag);
    }

    public static IEnumerable<object[]> CitaterUdenGenkendtDato =>
    [
        ["Der gælder uge 12."],
        ["Fristen er den 5. marts."],
        ["Fristen er den 5. mar 2027."],
        ["Fristen er den 5. MARTS 2027."],
        ["Fristen er den 1.3.2027."],
        ["Fristen er den 01–03-2027."],
        ["Fristen er 115-03-20271."],
        ["Fristen er den 5-3-2027."],
        ["Fristen er ved aflevering."]
    ];

    [Theory]
    [MemberData(nameof(CitaterUdenGenkendtDato))]
    public void US_4_2_Kriterie4_CitatUdenGenkendtDatoGiverAarsag(
        string citat)
    {
        var resultat = FristDatoAflaeser.Aflaes(
            citat,
            Fristtype.Absolut,
            null);

        Assert.Null(resultat.Dato);
        Assert.Equal(FristDatoAflaeser.DatoenKunneIkkeAflaeses, resultat.Aarsag);
    }

    public static IEnumerable<object[]> UgyldigeKalenderdatoer =>
    [
        ["31. februar 2027"],
        ["32-01-2027"],
        ["29.02.2027"],
        ["1/13-2027"]
    ];

    [Theory]
    [MemberData(nameof(UgyldigeKalenderdatoer))]
    public void US_4_2_Kriterie4_UgyldigKalenderdatoGiverAarsag(
        string citat)
    {
        var resultat = FristDatoAflaeser.Aflaes(
            citat,
            Fristtype.Absolut,
            null);

        Assert.Null(resultat.Dato);
        Assert.Equal(FristDatoAflaeser.DatoenKunneIkkeAflaeses, resultat.Aarsag);
    }

    [Theory]
    [InlineData("5. marts 2027 og 6. marts 2027")]
    [InlineData("5. marts 2027 og 05.03.2027")]
    [InlineData("5. marts 2027 og 32-01-2027")]
    public void US_4_2_Kriterie4_FlereDatokandidaterGiverAarsag(
        string citat)
    {
        var resultat = FristDatoAflaeser.Aflaes(
            citat,
            Fristtype.Absolut,
            null);

        Assert.Null(resultat.Dato);
        Assert.Equal(FristDatoAflaeser.DatoenKunneIkkeAflaeses, resultat.Aarsag);
    }

    public static IEnumerable<object?[]> RelativeEnheder =>
    [
        [Enhed.Arbejdsdage, FristDatoAflaeser.RegnesIArbejdsdage],
        [Enhed.Hverdage, FristDatoAflaeser.RegnesIHverdage],
        [Enhed.Dage, FristDatoAflaeser.AfhaengerAfEnHaendelse],
        [Enhed.Uger, FristDatoAflaeser.AfhaengerAfEnHaendelse],
        [Enhed.Maaneder, FristDatoAflaeser.AfhaengerAfEnHaendelse],
        [null, FristDatoAflaeser.AfhaengerAfEnHaendelse]
    ];

    [Theory]
    [MemberData(nameof(RelativeEnheder))]
    public void US_4_2_Kriterie4_RelativFristGiverAarsagEfterEnhed(
        Enhed? enhed,
        string forventetAarsag)
    {
        var resultat = FristDatoAflaeser.Aflaes(
            "Fristen er 5. marts 2027 efter hændelsen.",
            Fristtype.Relativ,
            enhed);

        Assert.Null(resultat.Dato);
        Assert.Equal(forventetAarsag, resultat.Aarsag);
    }
}
