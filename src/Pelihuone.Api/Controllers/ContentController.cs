using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pelihuone.Api.Contracts;
using Pelihuone.Api.Errors;
using Pelihuone.Api.Notifications;
using Pelihuone.Application.Content;
using Pelihuone.Application.Shared;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Api.Controllers;

/// <summary>
/// Sisältö: säännöt, pelit, toiveet, vikailmoitukset ja tiedotteet (rajapinta.md, Sisältö; spec 009). Ei sääntöjä.
/// </summary>
[ProducesResponseType<ErrorResponse>(StatusCodes.Status422UnprocessableEntity)]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
[ApiController]
[Route("api/v1")]
public sealed class ContentController : ControllerBase
{
    /// <summary>
    /// Lukee huoneen säännöt, sijainnin ja Discord-linkin.
    /// </summary>
    /// <param name="useCase">Lue säännöt.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja säännöt tai 404.</returns>
    [ProducesResponseType<GuidelinesDto>(StatusCodes.Status200OK)]
    [HttpGet("saannot")]
    [AllowAnonymous]
    public async Task<IActionResult> GetGuidelines([FromServices] GetGuidelines useCase, CancellationToken cancellationToken) =>
        RuleViolationMapper.Respond(await useCase.Execute(new GetGuidelinesQuery(), cancellationToken), view => Ok(GuidelinesDto.From(view)));

    /// <summary>
    /// Julkaisee säännöistä uuden version.
    /// </summary>
    /// <param name="request">Teksti, sijainti ja Discord-linkki.</param>
    /// <param name="useCase">Julkaise säännöt.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja uusi versio tai sääntövirhe.</returns>
    [ProducesResponseType<GuidelinesDto>(StatusCodes.Status200OK)]
    [HttpPut("saannot")]
    [Authorize]
    public async Task<IActionResult> UpdateGuidelines([FromBody] GuidelinesDto request, [FromServices] UpdateGuidelines useCase, CancellationToken cancellationToken)
    {
        if (request.Text is null)
        {
            return RuleViolationMapper.Invalid("Pyynnöstä puuttuu teksti.");
        }

        Result<GuidelinesView> guidelines = await useCase.Execute(new UpdateGuidelinesCommand(request.Text, request.Location, request.Discord), cancellationToken);
        return RuleViolationMapper.Respond(guidelines, view => Ok(GuidelinesDto.From(view)));
    }

    /// <summary>
    /// Listaa pelit asennuksineen.
    /// </summary>
    /// <param name="useCase">Listaa pelit.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja pelit.</returns>
    [ProducesResponseType<List<GameDto>>(StatusCodes.Status200OK)]
    [HttpGet("pelit")]
    [AllowAnonymous]
    public async Task<IActionResult> ListGames([FromServices] ListGames useCase, CancellationToken cancellationToken) =>
        RuleViolationMapper.Respond(await useCase.Execute(new ListGamesQuery(), cancellationToken), list => Ok(list.Select(GameDto.From).ToList()));

    /// <summary>
    /// Lisää pelin.
    /// </summary>
    /// <param name="request">Nimi, kuvaus ja asennukset.</param>
    /// <param name="useCase">Lisää peli.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>201 ja peli tai sääntövirhe.</returns>
    [ProducesResponseType<GameDto>(StatusCodes.Status201Created)]
    [HttpPost("pelit")]
    [Authorize]
    public async Task<IActionResult> AddGame([FromBody] GameDto request, [FromServices] AddGame useCase, CancellationToken cancellationToken)
    {
        if (!TryParseGame(request, out List<(Platform Platform, string Service, bool OwnAccount)> installations, out IActionResult? invalid))
        {
            return invalid;
        }

        Result<GameView> game = await useCase.Execute(new AddGameCommand(request.Name!, request.Description, installations), cancellationToken);
        return RuleViolationMapper.Respond(game, view => Created($"/api/v1/pelit/{view.Id}", GameDto.From(view)));
    }

    /// <summary>
    /// Muokkaa peliä; asennukset korvataan (spec 014).
    /// </summary>
    /// <param name="id">Pelin tunniste.</param>
    /// <param name="request">Nimi, kuvaus ja asennukset.</param>
    /// <param name="useCase">Muokkaa peliä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja peli tai sääntövirhe.</returns>
    [ProducesResponseType<GameDto>(StatusCodes.Status200OK)]
    [HttpPut("pelit/{id:guid}")]
    [Authorize]
    public async Task<IActionResult> UpdateGame(Guid id, [FromBody] GameDto request, [FromServices] UpdateGame useCase, CancellationToken cancellationToken)
    {
        if (!TryParseGame(request, out List<(Platform Platform, string Service, bool OwnAccount)> installations, out IActionResult? invalid))
        {
            return invalid;
        }

        Result<GameView> game = await useCase.Execute(new UpdateGameCommand(id, request.Name!, request.Description, installations), cancellationToken);
        return RuleViolationMapper.Respond(game, view => Ok(GameDto.From(view)));
    }

    /// <summary>
    /// Poistaa pelin (spec 014).
    /// </summary>
    /// <param name="id">Pelin tunniste.</param>
    /// <param name="useCase">Poista peli.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>204 tai sääntövirhe.</returns>
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [HttpDelete("pelit/{id:guid}")]
    [Authorize]
    public async Task<IActionResult> RemoveGame(Guid id, [FromServices] RemoveGame useCase, CancellationToken cancellationToken) =>
        RuleViolationMapper.Respond(await useCase.Execute(new RemoveGameCommand(id), cancellationToken), _ => NoContent());

    /// <summary>
    /// Listaa pelitoiveet uusin ensin.
    /// </summary>
    /// <param name="sivu">Sivu.</param>
    /// <param name="koko">Sivun koko.</param>
    /// <param name="useCase">Listaa toiveet.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja sivu toiveita.</returns>
    [ProducesResponseType<PageResponse<GameRequestDto>>(StatusCodes.Status200OK)]
    [HttpGet("pelitoiveet")]
    [Authorize]
    public async Task<IActionResult> ListGameRequests([FromQuery] int? sivu, [FromQuery] int? koko, [FromServices] ListGameRequests useCase, CancellationToken cancellationToken) =>
        RespondPage(await useCase.Execute(Page(sivu, koko), cancellationToken), GameRequestDto.From);

    /// <summary>
    /// Lisää pelitoiveen.
    /// </summary>
    /// <param name="request">Peli ja perustelu.</param>
    /// <param name="useCase">Toivo peliä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>201 ja toive tai sääntövirhe.</returns>
    [ProducesResponseType<GameRequestDto>(StatusCodes.Status201Created)]
    [HttpPost("pelitoiveet")]
    [Authorize]
    public async Task<IActionResult> RequestGame([FromBody] GameRequestDto request, [FromServices] RequestGame useCase, CancellationToken cancellationToken)
    {
        Result<GameRequestView> created = await useCase.Execute(new RequestGameCommand(request.Title ?? string.Empty, request.Reason), cancellationToken);
        return RuleViolationMapper.Respond(created, view => Created($"/api/v1/pelitoiveet/{view.Id}", GameRequestDto.From(view)));
    }

    /// <summary>
    /// Listaa vikailmoitukset uusin ensin.
    /// </summary>
    /// <param name="sivu">Sivu.</param>
    /// <param name="koko">Sivun koko.</param>
    /// <param name="useCase">Listaa vikailmoitukset.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja sivu ilmoituksia tai sääntövirhe.</returns>
    [ProducesResponseType<PageResponse<FaultReportDto>>(StatusCodes.Status200OK)]
    [HttpGet("vikailmoitukset")]
    [Authorize]
    public async Task<IActionResult> ListFaultReports([FromQuery] int? sivu, [FromQuery] int? koko, [FromServices] ListFaultReports useCase, CancellationToken cancellationToken) =>
        RespondPage(await useCase.Execute(Page(sivu, koko), cancellationToken), FaultReportDto.From);

    /// <summary>
    /// Ilmoittaa rikkinäisestä pelipisteestä.
    /// </summary>
    /// <param name="request">Piste ja kuvaus.</param>
    /// <param name="useCase">Ilmoita viasta.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>201 ja ilmoitus tai sääntövirhe.</returns>
    [ProducesResponseType<FaultReportDto>(StatusCodes.Status201Created)]
    [HttpPost("vikailmoitukset")]
    [SendNotifications]
    [Authorize]
    public async Task<IActionResult> ReportFault([FromBody] FaultReportDto request, [FromServices] ReportFault useCase, CancellationToken cancellationToken)
    {
        if (request.StationCode is null)
        {
            return RuleViolationMapper.Invalid("Pyynnöstä puuttuu pelipiste.");
        }

        Result<FaultReportView> report = await useCase.Execute(new ReportFaultCommand(request.StationCode, request.Description ?? string.Empty), cancellationToken);
        return RuleViolationMapper.Respond(report, view => Created($"/api/v1/vikailmoitukset/{view.Id}", FaultReportDto.From(view)));
    }

    /// <summary>
    /// Listaa tiedotteet uusin ensin.
    /// </summary>
    /// <param name="sivu">Sivu.</param>
    /// <param name="koko">Sivun koko.</param>
    /// <param name="useCase">Listaa tiedotteet.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja sivu tiedotteita.</returns>
    [ProducesResponseType<PageResponse<NewsDto>>(StatusCodes.Status200OK)]
    [HttpGet("tiedotteet")]
    [AllowAnonymous]
    public async Task<IActionResult> ListNews([FromQuery] int? sivu, [FromQuery] int? koko, [FromServices] ListNews useCase, CancellationToken cancellationToken) =>
        RespondPage(await useCase.Execute(Page(sivu, koko), cancellationToken), NewsDto.From);

    /// <summary>
    /// Julkaisee tiedotteen.
    /// </summary>
    /// <param name="request">Otsikko ja teksti.</param>
    /// <param name="useCase">Julkaise tiedote.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>201 ja tiedote tai sääntövirhe.</returns>
    [ProducesResponseType<NewsDto>(StatusCodes.Status201Created)]
    [HttpPost("tiedotteet")]
    [Authorize]
    public async Task<IActionResult> PublishNews([FromBody] NewsDto request, [FromServices] PublishNews useCase, CancellationToken cancellationToken)
    {
        Result<NewsView> post = await useCase.Execute(new PublishNewsCommand(request.Title ?? string.Empty, request.Body ?? string.Empty), cancellationToken);
        return RuleViolationMapper.Respond(post, view => Created($"/api/v1/tiedotteet/{view.Id}", NewsDto.From(view)));
    }

    /// <summary>
    /// Poistaa tiedotteen (spec 014).
    /// </summary>
    /// <param name="id">Tiedotteen tunniste.</param>
    /// <param name="useCase">Poista tiedote.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>204 tai sääntövirhe.</returns>
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [HttpDelete("tiedotteet/{id:guid}")]
    [Authorize]
    public async Task<IActionResult> RemoveNews(Guid id, [FromServices] RemoveNews useCase, CancellationToken cancellationToken) =>
        RuleViolationMapper.Respond(await useCase.Execute(new RemoveNewsCommand(id), cancellationToken), _ => NoContent());

    private static bool TryParseGame(
        GameDto request,
        out List<(Platform Platform, string Service, bool OwnAccount)> installations,
        [System.Diagnostics.CodeAnalysis.NotNullWhen(false)] out IActionResult? invalid)
    {
        installations = [];
        invalid = null;
        foreach (InstallationDto installation in request.Installations ?? [])
        {
            if (!Wire.TryParsePlatform(installation.Platform, out Platform platform) || installation.Service is null)
            {
                invalid = RuleViolationMapper.Invalid("Asennuksella on alusta (pc, ps5 tai switch) ja palvelu.");
                return false;
            }

            installations.Add((platform, installation.Service, installation.OwnAccount ?? false));
        }

        if (request.Name is null)
        {
            invalid = RuleViolationMapper.Invalid("Pyynnöstä puuttuu nimi.");
            return false;
        }

        return true;
    }

    private static PageQuery Page(int? sivu, int? koko) => new(sivu ?? 1, koko ?? Wire.DefaultPageSize);

    private IActionResult RespondPage<TView, TDto>(Result<Page<TView>> page, Func<TView, TDto> map) =>
        RuleViolationMapper.Respond(page, value => Ok(new PageResponse<TDto>(value.Items.Select(map).ToList(), value.PageNumber, value.PageSize, value.Total)));
}
