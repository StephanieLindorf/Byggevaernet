using Byggevaernet.Client;
using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Client.Overblik;
using Byggevaernet.Api.Analyser;
using Byggevaernet.Shared.Analyser;
using Byggevaernet.Shared.Overblik;

namespace Byggevaernet.Tests.Overblik;

public sealed class FristTidslinjeGrupperingTests
{
    [Fact]
    public void US_4_2_Kriterie3_OverskredneFristerLaeggesIKorrektGruppe()
    {
        var frister = new[]
        {
            Frist("Overskredet 1", FristStatus.Overskredet),
            Frist("Kommende 1", FristStatus.Kommende),
            Frist("Overskredet 2", FristStatus.Overskredet),
            Frist("Uden dato", null, aarsag: "Datoen kunne ikke aflæses")
        };

        var grupper = FristTidslinjeGruppering.Grupper(frister);

        Assert.Equal(
            ["Overskredet 1", "Overskredet 2"],
            grupper.Overskredne.Select(frist => frist.Frist.Beskrivelse));
        Assert.Equal(
            ["Kommende 1"],
            grupper.Kommende.Select(frist => frist.Frist.Beskrivelse));
        Assert.Equal(
            ["Uden dato"],
            grupper.UdenDato.Select(frist => frist.Frist.Beskrivelse));
    }

    [Fact]
    public void US_4_2_Kriterie1_FremhaevetOgKommendeFristerBevarerInputraekkefoelge()
    {
        var frister = new[]
        {
            Frist("Kommende 1. juni 2027", FristStatus.Kommende, new DateOnly(2027, 6, 1)),
            Frist("Fremhaevet 20. januar 2027", FristStatus.Fremhaevet, new DateOnly(2027, 1, 20)),
            Frist("Kommende 1. marts 2027", FristStatus.Kommende, new DateOnly(2027, 3, 1))
        };

        var grupper = FristTidslinjeGruppering.Grupper(frister);

        Assert.Empty(grupper.Overskredne);
        Assert.Equal(
            [
                "Kommende 1. juni 2027",
                "Fremhaevet 20. januar 2027",
                "Kommende 1. marts 2027"
            ],
            grupper.Kommende.Select(frist => frist.Frist.Beskrivelse));
        Assert.Empty(grupper.UdenDato);
    }

    [Fact]
    public void US_4_2_Kriterie4_FristUdenDatoLaeggesMedAarsagIKorrektGruppe()
    {
        var frister = new[]
        {
            Frist("Uden dato 1", null, aarsag: "Regnes i arbejdsdage"),
            Frist("Overskredet", FristStatus.Overskredet),
            Frist("Uden dato 2", null, aarsag: "Afhænger af en hændelse"),
            Frist("Kommende", FristStatus.Kommende)
        };

        var grupper = FristTidslinjeGruppering.Grupper(frister);

        Assert.Equal(
            ["Overskredet"],
            grupper.Overskredne.Select(frist => frist.Frist.Beskrivelse));
        Assert.Equal(
            ["Kommende"],
            grupper.Kommende.Select(frist => frist.Frist.Beskrivelse));
        Assert.Equal(
            ["Uden dato 1", "Uden dato 2"],
            grupper.UdenDato.Select(frist => frist.Frist.Beskrivelse));
    }

    private static OverblikFristDto Frist(
        string beskrivelse,
        FristStatus? status,
        DateOnly? dato = null,
        string? aarsag = null)
    {
        return new OverblikFristDto(
            Guid.NewGuid(),
            "Dokument",
            new FristDto(
                beskrivelse,
                $"Citat for {beskrivelse}",
                1,
                true,
                Fristtype.Absolut,
                null,
                null,
                null))
        {
            Dato = dato,
            Status = status,
            Aarsag = aarsag
        };
    }
}
