using Byggevaernet.Api.Models;
using Byggevaernet.Api.Services;
using Byggevaernet.Shared.Brugerkonto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Byggevaernet.Api.Controllers;

[ApiController]
[Route("api/brugerkonto")]
public sealed class BrugerkontoController(
    BrugerkontoService brugerkontoService,
    SignInManager<Bruger> signInManager) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("opret")]
    [ProducesResponseType<OpretBrugerkontoResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<OpretBrugerkontoResponse>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<OpretBrugerkontoResponse>> OpretAsync(
        OpretBrugerkontoRequest request,
        CancellationToken cancellationToken)
    {
        var result = await brugerkontoService.OpretAsync(request, cancellationToken);
        if (!result.ErVellykket)
        {
            return BadRequest(new OpretBrugerkontoResponse(false, result.Fejlbeskeder));
        }

        await signInManager.SignInAsync(result.Bruger!, isPersistent: true);

        return StatusCode(
            StatusCodes.Status201Created,
            new OpretBrugerkontoResponse(true, []));
    }
}
