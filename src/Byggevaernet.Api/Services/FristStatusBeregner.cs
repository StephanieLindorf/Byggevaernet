using Byggevaernet.Shared.Dokumenter;

namespace Byggevaernet.Api.Services;

public static class FristStatusBeregner
{
    public static FristStatus Beregn(DateOnly dato, DateOnly iDag)
    {
        if (dato < iDag)
        {
            return FristStatus.Overskredet;
        }

        return dato <= iDag.AddDays(14)
            ? FristStatus.Fremhaevet
            : FristStatus.Kommende;
    }

    public static DateOnly HentDagsDato(TimeProvider tidsudbyder)
    {
        var tidszone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");
        var lokalTid = TimeZoneInfo.ConvertTime(
            tidsudbyder.GetUtcNow(),
            tidszone);
        return DateOnly.FromDateTime(lokalTid.DateTime);
    }
}
