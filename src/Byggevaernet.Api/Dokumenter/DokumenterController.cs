using Byggevaernet.Shared;
using Byggevaernet.Shared.Dokumenter;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Byggevaernet.Shared.Analyser;
using Byggevaernet.Shared.Overblik;

namespace Byggevaernet.Api.Dokumenter;

[ApiController]
[Route("api/dokumenter")]
public sealed class DokumenterController(DokumentService dokumentService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<UploadDokumentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<DokumentFejlResponse>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UploadDokumentResponse>> UploadAsync(
        [FromForm] IFormFile fil,
        [FromForm] DokumentKategori? kategori,
        CancellationToken cancellationToken)
    {
        var brugerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (brugerId is null)
        {
            return Unauthorized();
        }

        var resultat = await dokumentService.UploadAsync(
            brugerId,
            fil,
            kategori,
            cancellationToken);
        if (!resultat.ErVellykket)
        {
            return BadRequest(new DokumentFejlResponse(resultat.Fejlbeskeder));
        }

        return Created(
            $"/api/dokumenter/{resultat.Dokument!.Id}",
            new UploadDokumentResponse(resultat.Dokument));
    }

    [HttpGet]
    [ProducesResponseType<HentDokumentlisteResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HentDokumentlisteResponse>> HentListeAsync(
        CancellationToken cancellationToken)
    {
        var brugerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (brugerId is null)
        {
            return Unauthorized();
        }

        return Ok(await dokumentService.HentListeAsync(brugerId, cancellationToken));
    }

    [HttpGet("{dokumentId:guid}")]
    [ProducesResponseType<HentDokumentDetaljerResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HentDokumentDetaljerResponse>> HentDetaljerAsync(
        Guid dokumentId,
        CancellationToken cancellationToken)
    {
        var brugerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (brugerId is null)
        {
            return Unauthorized();
        }

        var dokument = await dokumentService.HentDetaljerAsync(
            brugerId,
            dokumentId,
            cancellationToken);
        if (dokument is null)
        {
            return NotFound();
        }

        return Ok(new HentDokumentDetaljerResponse(dokument));
    }

    [HttpPut("{dokumentId:guid}")]
    [ProducesResponseType<OpdaterDokumentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<DokumentFejlResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OpdaterDokumentResponse>> OpdaterAsync(
        Guid dokumentId,
        [FromBody] OpdaterDokumentRequest request,
        CancellationToken cancellationToken)
    {
        var brugerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (brugerId is null)
        {
            return Unauthorized();
        }

        var resultat = await dokumentService.OpdaterAsync(
            brugerId,
            dokumentId,
            request,
            cancellationToken);
        if (!resultat.DokumentFindes)
        {
            return NotFound();
        }

        if (resultat.Fejlbeskeder.Count > 0)
        {
            return BadRequest(new DokumentFejlResponse(resultat.Fejlbeskeder));
        }

        return Ok(new OpdaterDokumentResponse(resultat.Dokument!));
    }

    [HttpPost("{dokumentId:guid}/analyse")]
    [ProducesResponseType<StartAnalyseResponse>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<FejlResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StartAnalyseResponse>> StartAnalyseAsync(
        Guid dokumentId,
        CancellationToken cancellationToken)
    {
        var brugerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (brugerId is null)
        {
            return Unauthorized();
        }

        var resultat = await dokumentService.StartAnalyseAsync(
            brugerId,
            dokumentId,
            cancellationToken);
        if (!resultat.DokumentFindes)
        {
            return NotFound();
        }

        if (resultat.Fejlbesked is not null)
        {
            return BadRequest(new FejlResponse([resultat.Fejlbesked]));
        }

        return Accepted(
            $"/api/dokumenter/{dokumentId}/analyse",
            new StartAnalyseResponse(resultat.AnalyseId!.Value));
    }

    [HttpGet("{dokumentId:guid}/analyse")]
    [ProducesResponseType<HentAnalyseStatusResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HentAnalyseStatusResponse>> HentAnalyseStatusAsync(
        Guid dokumentId,
        CancellationToken cancellationToken)
    {
        var brugerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (brugerId is null)
        {
            return Unauthorized();
        }

        var resultat = await dokumentService.HentAnalyseStatusAsync(
            brugerId,
            dokumentId,
            cancellationToken);
        if (!resultat.DokumentFindes)
        {
            return NotFound();
        }

        return Ok(resultat.Status ?? new HentAnalyseStatusResponse(null, null));
    }

    [HttpGet("{dokumentId:guid}/analyse/fund")]
    [ProducesResponseType<HentAnalyseFundResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HentAnalyseFundResponse>> HentAnalyseFundAsync(
        Guid dokumentId,
        CancellationToken cancellationToken)
    {
        var brugerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (brugerId is null)
        {
            return Unauthorized();
        }

        var resultat = await dokumentService.HentAnalyseFundAsync(
            brugerId,
            dokumentId,
            cancellationToken);
        if (!resultat.DokumentFindes)
        {
            return NotFound();
        }

        return Ok(resultat.Fund);
    }

    [HttpGet("overblik")]
    [ProducesResponseType<HentOverblikResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HentOverblikResponse>> HentOverblikAsync(
        CancellationToken cancellationToken)
    {
        var brugerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (brugerId is null)
        {
            return Unauthorized();
        }

        return Ok(await dokumentService.HentOverblikAsync(brugerId, cancellationToken));
    }

    [HttpDelete("{dokumentId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SletAsync(
        Guid dokumentId,
        CancellationToken cancellationToken)
    {
        var brugerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (brugerId is null)
        {
            return Unauthorized();
        }

        var slettet = await dokumentService.SletAsync(
            brugerId,
            dokumentId,
            cancellationToken);
        return slettet ? NoContent() : NotFound();
    }
}
