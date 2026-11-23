using System.Security.Cryptography;
using System.Text;

namespace Byggevaernet.Evaluering;

public static class PromptHash
{
    public static string BeregnPromptSha256(string tekst)
    {
        ArgumentNullException.ThrowIfNull(tekst);

        var normaliseretTekst = tekst.ReplaceLineEndings("\n");
        var bytes = Encoding.UTF8.GetBytes(normaliseretTekst);
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }
}
