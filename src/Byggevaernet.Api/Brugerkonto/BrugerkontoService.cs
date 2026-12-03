using Byggevaernet.Api.Data;
using Byggevaernet.Shared.Brugerkonto;
using Microsoft.AspNetCore.Identity;
using Byggevaernet.Api.Dokumenter;

namespace Byggevaernet.Api.Brugerkonto;

public sealed class BrugerkontoService(
    ByggevaernetDbContext context,
    UserManager<Bruger> userManager,
    IdentityErrorDescriber errorDescriber)
{
    public async Task<OpretBrugerkontoResultat> OpretAsync(
        OpretBrugerkontoRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Adgangskode != request.GentagAdgangskode)
        {
            return OpretBrugerkontoResultat.Fejlet(["Adgangskoderne er ikke ens."]);
        }

        if (await userManager.FindByEmailAsync(request.Email) is not null)
        {
            return OpretBrugerkontoResultat.Fejlet(
                [errorDescriber.DuplicateEmail(request.Email).Description]);
        }

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var bruger = new Bruger
        {
            UserName = request.Email,
            Email = request.Email
        };

        var result = await userManager.CreateAsync(bruger, request.Adgangskode);
        if (!result.Succeeded)
        {
            var duplicateEmailError = result.Errors.FirstOrDefault(error =>
                error.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                    or nameof(IdentityErrorDescriber.DuplicateUserName));

            if (duplicateEmailError is not null)
            {
                return OpretBrugerkontoResultat.Fejlet(
                    [errorDescriber.DuplicateEmail(request.Email).Description]);
            }

            return OpretBrugerkontoResultat.Fejlet(
                result.Errors.Select(error => error.Description).ToArray());
        }

        context.Byggeprojekter.Add(new Byggeprojekt
        {
            Id = Guid.NewGuid(),
            Oprettet = DateTimeOffset.UtcNow,
            BrugerId = bruger.Id
        });

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return OpretBrugerkontoResultat.Vellykket(bruger);
    }
}
