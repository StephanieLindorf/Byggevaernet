using Byggevaernet.Api.Models;
using Byggevaernet.Api.Services;
using Byggevaernet.Shared.Brugerkonto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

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

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType<LogIndResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<LogIndResponse>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<LogIndResponse>> LogIndAsync(LogIndRequest request)
    {
        var result = await signInManager.PasswordSignInAsync(
            request.Email,
            request.Adgangskode,
            isPersistent: true,
            lockoutOnFailure: false);

        if (!result.Succeeded)
        {
            return BadRequest(new LogIndResponse(false, ["E-mail eller adgangskode er forkert."]));
        }

        return Ok(new LogIndResponse(true, []));
    }

    [Authorize]
    [HttpGet("session")]
    [ProducesResponseType<BrugerSessionResponse>(StatusCodes.Status200OK)]
    public ActionResult<BrugerSessionResponse> HentSession()
    {
        var email = User.FindFirstValue(ClaimTypes.Email)
            ?? throw new InvalidOperationException("Den godkendte bruger mangler en e-mailadresse.");

        return Ok(new BrugerSessionResponse(email));
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> LogUdAsync()
    {
        await signInManager.SignOutAsync();
        return NoContent();
    }
}
