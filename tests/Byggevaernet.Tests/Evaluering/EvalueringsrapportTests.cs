using System.Globalization;
using Byggevaernet.Evaluering;
using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Api.Dokumenter;
using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Tests.Evaluering;

public sealed class EvalueringsrapportTests
{
    [Fact]
    public void Evalueringsrapport_TaellerAlleFacitfundSomOverseteVedUgyldigtSvar()
    {
        var resultat = Evalueringsrapport.Beregn(
        [
            Dokument("ugyldigt", EvalueringsUdfald.UgyldigtSvar, facitfund:
            [
                Facit("F1", EvalueringsFundtype.Frist, "a"),
                Facit("F2", EvalueringsFundtype.Frist, "b"),
                Facit("O1", EvalueringsFundtype.OekonomiskForhold, "c")
            ])
        ]);

        Assert.Equal(2, Maaling(resultat, EvalueringsFundtype.Frist).Oversete);
        Assert.Equal(1, Maaling(resultat, EvalueringsFundtype.OekonomiskForhold).Oversete);
        Assert.Equal(new EvalueringsAndel(0, 1), resultat.DokumenterMedGyldigtSvar);
        Assert.Equal(
            [
                new EvalueringsUdfaldMaaling(EvalueringsUdfald.Gyldigt, 0),
                new EvalueringsUdfaldMaaling(EvalueringsUdfald.UgyldigtSvar, 1),
                new EvalueringsUdfaldMaaling(EvalueringsUdfald.Timeout, 0),
                new EvalueringsUdfaldMaaling(EvalueringsUdfald.KontekstOverskredet, 0)
            ],
            resultat.DokumenterPrUdfald);
    }

    [Fact]
    public void Evalueringsrapport_TaellerAlleFacitfundSomOverseteVedTimeout()
    {
        var resultat = Evalueringsrapport.Beregn(
        [
            Dokument("timeout", EvalueringsUdfald.Timeout, facitfund:
            [
                Facit("F1", EvalueringsFundtype.Frist, "a"),
                Facit("F2", EvalueringsFundtype.Frist, "b")
            ])
        ]);

        Assert.Equal(2, resultat.Dokumenter[0].Oversete);
        Assert.Equal(new EvalueringsAndel(0, 1), resultat.DokumenterMedGyldigtSvar);
    }

    [Fact]
    public void Evalueringsrapport_TaellerAlleFacitfundSomOverseteVedKontekstOverskredet()
    {
        var resultat = Evalueringsrapport.Beregn(
        [
            Dokument(
                "for langt",
                EvalueringsUdfald.KontekstOverskredet,
                facitfund: [Facit("F1", EvalueringsFundtype.Frist, "a")])
        ]);

        Assert.Equal(1, resultat.Dokumenter[0].Oversete);
        Assert.Equal(new EvalueringsAndel(0, 1), resultat.DokumenterMedGyldigtSvar);
    }

    [Fact]
    public void Evalueringsrapport_ViserNaevnerNulSomNA()
    {
        var markdown = Formater(Evalueringsrapport.Beregn([]));

        Assert.Equal(8, markdown.Split("N/A").Length - 1);
        Assert.DoesNotContain("NaN", markdown);
    }

    [Fact]
    public void Evalueringsrapport_BeregnerPraecisionOgRecall()
    {
        var resultat = Evalueringsrapport.Beregn(
        [
            Dokument(
                "maaling",
                modelfund:
                [
                    Model("fundet en", EvalueringsFundtype.Frist),
                    Model("fundet to", EvalueringsFundtype.Frist),
                    Model("falsk", EvalueringsFundtype.Frist)
                ],
                facitfund:
                [
                    Facit("F1", EvalueringsFundtype.Frist, "fundet en"),
                    Facit("F2", EvalueringsFundtype.Frist, "fundet to"),
                    Facit("F3", EvalueringsFundtype.Frist, "overset en"),
                    Facit("F4", EvalueringsFundtype.Frist, "overset to")
                ])
        ]);

        var maaling = Maaling(resultat, EvalueringsFundtype.Frist);
        Assert.Equal(2, maaling.Fundne);
        Assert.Equal(2, maaling.Oversete);
        Assert.Equal(1, maaling.Falske);
        Assert.Equal(new EvalueringsAndel(2, 3), maaling.Praecision);
        Assert.Equal(new EvalueringsAndel(2, 4), maaling.Recall);
    }

    [Fact]
    public void Evalueringsrapport_TaellerKorrektSideKunForMatchedeFund()
    {
        var resultat = Evalueringsrapport.Beregn(
        [
            Dokument(
                "sider",
                modelfund:
                [
                    Model("matchet", EvalueringsFundtype.Frist, 9),
                    Model("falsk", EvalueringsFundtype.Frist, 1)
                ],
                facitfund: [Facit("F1", EvalueringsFundtype.Frist, "matchet", 1)])
        ]);

        Assert.Equal(new EvalueringsAndel(0, 1), resultat.KorrektSide);
    }

    [Fact]
    public void Evalueringsrapport_TaellerVerificeredeCitaterForAlleModelfund()
    {
        var resultat = Evalueringsrapport.Beregn(
        [
            Dokument(
                "verificering",
                modelfund:
                [
                    Model("matchet", EvalueringsFundtype.Frist, verificeret: true),
                    Model("falsk", EvalueringsFundtype.Frist, verificeret: true),
                    Model("falsk2", EvalueringsFundtype.Frist, verificeret: false)
                ],
                facitfund: [Facit("F1", EvalueringsFundtype.Frist, "matchet")])
        ]);

        Assert.Equal(new EvalueringsAndel(2, 3), resultat.VerificeredeCitater);
    }

    [Fact]
    public void Evalueringsrapport_TaellerKorrektFristtypeKunForMatchedeFrister()
    {
        var resultat = Evalueringsrapport.Beregn(
        [
            Dokument(
                "fristtyper",
                modelfund:
                [
                    Model("korrekt", EvalueringsFundtype.Frist, fristtype: Fristtype.Absolut),
                    Model("forkert", EvalueringsFundtype.Frist, fristtype: Fristtype.Relativ),
                    Model("okonomi", EvalueringsFundtype.OekonomiskForhold),
                    Model("falsk", EvalueringsFundtype.Frist, fristtype: Fristtype.Absolut)
                ],
                facitfund:
                [
                    Facit("F1", EvalueringsFundtype.Frist, "korrekt", fristtype: Fristtype.Absolut),
                    Facit("F2", EvalueringsFundtype.Frist, "forkert", fristtype: Fristtype.Absolut),
                    Facit("O1", EvalueringsFundtype.OekonomiskForhold, "okonomi")
                ])
        ]);

        Assert.Equal(new EvalueringsAndel(1, 2), resultat.KorrektFristtype);
    }

    [Fact]
    public void Evalueringsrapport_AcceptererSammeFacitIdIToDokumenter()
    {
        var resultat = Evalueringsrapport.Beregn(
        [
            Dokument("foerste", modelfund: [Model("samme", EvalueringsFundtype.Frist)],
                facitfund: [Facit("F1", EvalueringsFundtype.Frist, "samme")]),
            Dokument("andet", modelfund: [Model("samme", EvalueringsFundtype.Frist)],
                facitfund: [Facit("F1", EvalueringsFundtype.Frist, "samme")])
        ]);

        Assert.Equal(2, Maaling(resultat, EvalueringsFundtype.Frist).Fundne);
    }

    [Fact]
    public void Evalueringsrapport_VaelgerIkkeFundMedStoersteOverlap()
    {
        var resultat = Evalueringsrapport.Beregn(
        [
            Dokument(
                "overlap",
                modelfund: [Model("a b c d", EvalueringsFundtype.Frist)],
                ikkeFund:
                [
                    new IkkeFund(1, "a b x y", "foerste"),
                    new IkkeFund(1, "a b c y", "andet")
                ])
        ]);

        Assert.Equal("andet", Assert.Single(resultat.FalskeFund).Begrundelse);
    }

    [Fact]
    public void Evalueringsrapport_ViserIngenBegrundelseVedOverlapUnderHalvdelen()
    {
        var resultat = Evalueringsrapport.Beregn(
        [
            Dokument(
                "under",
                modelfund: [Model("a b c", EvalueringsFundtype.Frist)],
                ikkeFund: [new IkkeFund(1, "a x y", "ingen")])
        ]);

        Assert.Null(Assert.Single(resultat.FalskeFund).Begrundelse);
        Assert.Contains("| Frister | 1 | a b c | Nej |  |", Formater(resultat));
    }

    [Fact]
    public void Evalueringsrapport_ToFalskeFundKanPegePaaSammeIkkeFund()
    {
        var resultat = Evalueringsrapport.Beregn(
        [
            Dokument(
                "samme ikkeFund",
                modelfund:
                [
                    Model("a b", EvalueringsFundtype.Frist),
                    Model("a b", EvalueringsFundtype.OekonomiskForhold)
                ],
                ikkeFund: [new IkkeFund(1, "a b", "faelles")])
        ]);

        Assert.Equal(2, resultat.FalskeFund.Count);
        Assert.All(resultat.FalskeFund, fund => Assert.Equal("faelles", fund.Begrundelse));
    }

    [Fact]
    public void Evalueringsrapport_VaelgerFoersteIkkeFundVedLigeOverlap()
    {
        var resultat = Evalueringsrapport.Beregn(
        [
            Dokument(
                "lige",
                modelfund: [Model("a b", EvalueringsFundtype.Frist)],
                ikkeFund:
                [
                    new IkkeFund(1, "a b", "foerst"),
                    new IkkeFund(1, "a b", "andet")
                ])
        ]);

        Assert.Equal("foerst", Assert.Single(resultat.FalskeFund).Begrundelse);
    }

    private static EvalueringsDokumentResultat Dokument(
        string navn,
        EvalueringsUdfald udfald = EvalueringsUdfald.Gyldigt,
        IReadOnlyList<EvalueringsModelfund>? modelfund = null,
        IReadOnlyList<EvalueringsFacitfund>? facitfund = null,
        IReadOnlyList<IkkeFund>? ikkeFund = null,
        TimeSpan? svartid = null) =>
        new(navn, udfald, svartid ?? TimeSpan.Zero, modelfund ?? [], facitfund ?? [], ikkeFund ?? []);

    private static EvalueringsModelfund Model(
        string citat,
        EvalueringsFundtype fundtype,
        int side = 1,
        bool verificeret = false,
        Fristtype? fristtype = null) =>
        new(fundtype, citat, side, verificeret,
            fristtype ?? (fundtype == EvalueringsFundtype.Frist ? Fristtype.Absolut : null));

    private static EvalueringsFacitfund Facit(
        string id,
        EvalueringsFundtype fundtype,
        string citat,
        int side = 1,
        Fristtype? fristtype = null) =>
        new(id, fundtype, side, citat,
            fristtype ?? (fundtype == EvalueringsFundtype.Frist ? Fristtype.Absolut : null),
            null, null, null);

    private static EvalueringsFundtypeMaaling Maaling(
        EvalueringsrapportResultat resultat,
        EvalueringsFundtype fundtype) =>
        Assert.Single(
            resultat.FundtypeMaalinger,
            maaling => maaling.Fundtype == fundtype);

    private static string Formater(EvalueringsrapportResultat resultat) =>
        EvalueringsrapportFormatter.Formater(
            resultat,
            new(
                new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero),
                "testmodel",
                16384,
                0,
                false,
                "systemhash",
                "skemahash"));

    [Fact]
    public void Evalueringsrapport_IkkeFundAendrerIkkeTal()
    {
        var med = Evalueringsrapport.Beregn(
        [
            Dokument(
                "med",
                modelfund:
                [
                    Model("fundet", EvalueringsFundtype.Frist),
                    Model("falsk a b", EvalueringsFundtype.Frist)
                ],
                facitfund: [Facit("F1", EvalueringsFundtype.Frist, "fundet")],
                ikkeFund: [new IkkeFund(1, "falsk a b", "forklaring")])
        ]);
        var uden = Evalueringsrapport.Beregn(
        [
            Dokument(
                "uden",
                modelfund:
                [
                    Model("fundet", EvalueringsFundtype.Frist),
                    Model("falsk a b", EvalueringsFundtype.Frist)
                ],
                facitfund: [Facit("F1", EvalueringsFundtype.Frist, "fundet")])
        ]);

        Assert.Equal(med.FundtypeMaalinger, uden.FundtypeMaalinger);
        Assert.Equal(1, Maaling(med, EvalueringsFundtype.Frist).Falske);
        Assert.Equal(1, Maaling(uden, EvalueringsFundtype.Frist).Falske);
        Assert.Equal("forklaring", Assert.Single(med.FalskeFund).Begrundelse);
    }

    [Fact]
    public void Evalueringsrapport_FormatererProcenterMedKommaOgEnDecimal()
    {
        var gammelCulture = CultureInfo.CurrentCulture;
        var gammelUiCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
            var resultat = Evalueringsrapport.Beregn(
            [
                Dokument(
                    "procent",
                    modelfund:
                    [
                        Model("a", EvalueringsFundtype.Frist),
                        Model("b", EvalueringsFundtype.Frist),
                        Model("c", EvalueringsFundtype.Frist)
                    ],
                    facitfund: [Facit("F1", EvalueringsFundtype.Frist, "a")])
            ]);

            var markdown = Formater(resultat);
            Assert.Contains("1/3 (33,3 %)", markdown);
            Assert.DoesNotContain("33.3 %", markdown);
        }
        finally
        {
            CultureInfo.CurrentCulture = gammelCulture;
            CultureInfo.CurrentUICulture = gammelUiCulture;
        }
    }

    [Fact]
    public void Evalueringsrapport_ViserSvartidSammenMedUdfald()
    {
        var gammelCulture = CultureInfo.CurrentCulture;
        var gammelUiCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
            var markdown = Formater(Evalueringsrapport.Beregn(
            [
                Dokument("timeout", EvalueringsUdfald.Timeout,
                    svartid: TimeSpan.FromSeconds(1.2))
            ]));

            Assert.Contains("| timeout | Timeout | 1,2 |", markdown);
        }
        finally
        {
            CultureInfo.CurrentCulture = gammelCulture;
            CultureInfo.CurrentUICulture = gammelUiCulture;
        }
    }

    [Fact]
    public void Evalueringsrapport_ViserOverseteFundMedDokumentIdFundtypeOgSide()
    {
        var markdown = Formater(Evalueringsrapport.Beregn(
        [
            Dokument(
                "dokument",
                facitfund: [Facit("F1", EvalueringsFundtype.Frist, "mangler", 2)])
        ]));

        Assert.Contains("| dokument | F1 | Frister | 2 |", markdown);
    }

    [Fact]
    public void Evalueringsrapport_ViserFalskeFundMedBegrundelseOgTomBegrundelse()
    {
        var markdown = Formater(Evalueringsrapport.Beregn(
        [
            Dokument(
                "dokument",
                modelfund:
                [
                    Model("a|b\nc", EvalueringsFundtype.Frist, verificeret: true),
                    Model("x y", EvalueringsFundtype.Frist)
                ],
                ikkeFund: [new IkkeFund(1, "a|b\nc", "begrundelse")])
        ]));

        Assert.Contains("| dokument | Frister | 1 | a\\|b c | Ja | begrundelse |", markdown);
        Assert.Contains("| dokument | Frister | 1 | x y | Nej |  |", markdown);
        Assert.Single(markdown.Split('\n'), linje => linje.Contains("a\\|b c"));
    }

    [Fact]
    public void Evalueringsrapport_ViserOverskriftensModelKontextTemperaturThinkOgHashes()
    {
        var markdown = Formater(Evalueringsrapport.Beregn([]));

        Assert.Contains("- Tidspunkt: 2026-01-01 12:00:00 +00:00", markdown);
        Assert.Contains("- Model: testmodel", markdown);
        Assert.Contains("- Kontekstvindue: 16384", markdown);
        Assert.Contains("- Temperatur: 0", markdown);
        Assert.Contains("- Think: False", markdown);
        Assert.Contains("- Systemprompt SHA-256: systemhash", markdown);
        Assert.Contains("- Skema SHA-256: skemahash", markdown);
    }

    [Fact]
    public void PromptHash_BeregnerSammeHashForCRLFOgLF()
    {
        const string forventet =
            "911169ddaaf146aff539f58c26c489af3b892dff0fe283c1c264c65ae5aa59a2";

        Assert.Equal(forventet, PromptHash.BeregnPromptSha256("a\r\nb\r\n"));
        Assert.Equal(forventet, PromptHash.BeregnPromptSha256("a\nb\n"));
    }

    [Fact]
    public void Evalueringsrapport_TaellerFundtyperHverForSig()
    {
        var resultat = Evalueringsrapport.Beregn(
        [
            Dokument(
                "typer",
                modelfund: [Model("økonomi", EvalueringsFundtype.OekonomiskForhold)],
                facitfund: [Facit("F1", EvalueringsFundtype.Frist, "frist")])
        ]);

        var frister = Maaling(resultat, EvalueringsFundtype.Frist);
        var oekonomi = Maaling(resultat, EvalueringsFundtype.OekonomiskForhold);
        Assert.Equal((0, 1, 0), (frister.Fundne, frister.Oversete, frister.Falske));
        Assert.Equal((0, 0, 1), (oekonomi.Fundne, oekonomi.Oversete, oekonomi.Falske));
    }

    [Fact]
    public void Evalueringsrapport_BrugerEnTilEnMatchning()
    {
        var resultat = Evalueringsrapport.Beregn(
        [
            Dokument(
                "en til en",
                modelfund:
                [
                    Model("samme", EvalueringsFundtype.Frist),
                    Model("samme", EvalueringsFundtype.Frist)
                ],
                facitfund: [Facit("F1", EvalueringsFundtype.Frist, "samme")])
        ]);

        var maaling = Maaling(resultat, EvalueringsFundtype.Frist);
        Assert.Equal(1, maaling.Fundne);
        Assert.Equal(1, maaling.Falske);
    }
}
