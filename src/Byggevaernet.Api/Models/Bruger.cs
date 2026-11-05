using Microsoft.AspNetCore.Identity;

namespace Byggevaernet.Api.Models;

public class Bruger : IdentityUser
{
    public Byggeprojekt Byggeprojekt { get; set; } = null!;
}
