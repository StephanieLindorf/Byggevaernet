using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Api.Analyser;

namespace Byggevaernet.Api.Dokumenter;

public class Dokument
{
    public Guid Id { get; set; }

    public string Navn { get; set; } = null!;

    public DokumentKategori Kategori { get; set; }

    public long Filstoerrelse { get; set; }

    public DateTimeOffset Uploadet { get; set; }

    public int AntalSider { get; set; }

    public Analysegrundlag Analysegrundlag { get; set; }

    public Guid ByggeprojektId { get; set; }

    public Byggeprojekt Byggeprojekt { get; set; } = null!;

    public DokumentFil DokumentFil { get; set; } = null!;

    public ICollection<Side> Sider { get; set; } = new List<Side>();

    public Analyse? Analyse { get; set; }
}
