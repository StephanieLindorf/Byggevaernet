using Microsoft.AspNetCore.Identity;
using Byggevaernet.Api.Dokumenter;

namespace Byggevaernet.Api.Brugerkonto;

public class Bruger : IdentityUser
{
    public Byggeprojekt Byggeprojekt { get; set; } = null!;
}
