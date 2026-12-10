using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pelihuone.Api.Contracts;
using Pelihuone.Api.Errors;
using Pelihuone.Api.Notifications;
using Pelihuone.Application.Bookings;
using Pelihuone.Application.Shared;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Api.Controllers;

/// <summary>
/// Varaukset (rajapinta.md, Varaukset; spec 001). Ei sääntöjä: pyyntö komennoksi, tulos vastaukseksi (kielto 1).
/// </summary>
[ProducesResponseType<ErrorResponse>(StatusCodes.Status422UnprocessableEntity)]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
[ApiController]
[Route("api/v1/varaukset")]
[Authorize]
public sealed class BookingsController : ControllerBase
{
    /// <summary>
    /// Varaa pelipisteen.
    /// </summary>
    /// <param name="request">Piste, alku, loppu ja käyttötapa.</param>
    /// <param name="useCase">Varaa pelipiste.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>201 ja varaus tai sääntövirhe.</returns>
    [ProducesResponseType<BookingResponse>(StatusCodes.Status201Created)]
    [HttpPost]
    public async Task<IActionResult> Book([FromBody] BookStationRequest request, [FromServices] BookStation useCase, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.StationCode) || request.Start is null || request.End is null)
        {
            return RuleViolationMapper.Invalid("Pyynnöstä puuttuu pelipiste, alku tai loppu.");
        }

        if (!Wire.TryParseInstant(request.Start, out DateTimeOffset start) || !Wire.TryParseInstant(request.End, out DateTimeOffset end))
        {
            return RuleViolationMapper.Invalid("Alku ja loppu ovat ISO 8601 -hetkiä aikavyöhykkeen kanssa, esim. 2027-01-11T10:00:00+02:00.");
        }

        if (!Wire.TryParseMode(request.Mode, out SwitchMode? mode))
        {
            return RuleViolationMapper.Invalid("Käyttötapa on tv tai kasikonsoli.");
        }

        Result<BookingView> booking = await useCase.Execute(new BookStationCommand(request.StationCode, start, end, mode), cancellationToken);
        return RuleViolationMapper.Respond(booking, view => CreatedAtAction(nameof(Get), new { id = view.Id }, BookingResponse.From(view)));
    }

    /// <summary>
    /// Lukee yhden varauksen: oman tai adminille kenen tahansa.
    /// </summary>
    /// <param name="id">Varauksen tunniste.</param>
    /// <param name="useCase">Lue varaus.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja varaus tai sääntövirhe.</returns>
    [ProducesResponseType<BookingResponse>(StatusCodes.Status200OK)]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, [FromServices] GetBooking useCase, CancellationToken cancellationToken)
    {
        Result<BookingView> booking = await useCase.Execute(new GetBookingQuery(id), cancellationToken);
        return RuleViolationMapper.Respond(booking, view => Ok(BookingResponse.From(view)));
    }

    /// <summary>
    /// Peruu varauksen ennen sen alkua.
    /// </summary>
    /// <param name="id">Varauksen tunniste.</param>
    /// <param name="useCase">Peru varaus.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>204 tai sääntövirhe.</returns>
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [HttpDelete("{id:guid}")]
    [SendNotifications]
    public async Task<IActionResult> Cancel(Guid id, [FromServices] CancelBooking useCase, CancellationToken cancellationToken)
    {
        Result<BookingView> booking = await useCase.Execute(new CancelBookingCommand(id), cancellationToken);
        return RuleViolationMapper.Respond(booking, _ => NoContent());
    }

    /// <summary>
    /// Lopettaa käynnissä olevan varauksen etuajassa (spec 003, sääntö 11).
    /// </summary>
    /// <param name="id">Varauksen tunniste.</param>
    /// <param name="useCase">Lopeta etuajassa.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja lyhennetty varaus tai sääntövirhe.</returns>
    [ProducesResponseType<BookingResponse>(StatusCodes.Status200OK)]
    [HttpPost("{id:guid}/lopetus")]
    public async Task<IActionResult> EndEarly(Guid id, [FromServices] EndBookingEarly useCase, CancellationToken cancellationToken)
    {
        Result<BookingView> booking = await useCase.Execute(new EndBookingEarlyCommand(id), cancellationToken);
        return RuleViolationMapper.Respond(booking, view => Ok(BookingResponse.From(view)));
    }

    /// <summary>
    /// Siirtää tai pidentää varauksen ennen sen alkua (spec 004). Pelkkä <c>loppu</c> on pidennys, muuten siirto.
    /// </summary>
    /// <param name="id">Varauksen tunniste.</param>
    /// <param name="request">Uudet arvot.</param>
    /// <param name="move">Siirrä varaus.</param>
    /// <param name="extend">Pidennä varaus.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja varaus tai sääntövirhe.</returns>
    [ProducesResponseType<BookingResponse>(StatusCodes.Status200OK)]
    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateBookingRequest request, [FromServices] MoveBooking move, [FromServices] ExtendBooking extend, CancellationToken cancellationToken)
    {
        if (request.StationCode is null && request.Start is null && request.End is null && request.Mode is null)
        {
            return RuleViolationMapper.Invalid("Anna vähintään yksi muutettava kenttä: pelipiste, alku, loppu tai kayttotapa.");
        }

        DateTimeOffset? start = null;
        DateTimeOffset? end = null;
        if ((request.Start is not null && !TryInstant(request.Start, out start)) || (request.End is not null && !TryInstant(request.End, out end)))
        {
            return RuleViolationMapper.Invalid("Alku ja loppu ovat ISO 8601 -hetkiä aikavyöhykkeen kanssa.");
        }

        if (!Wire.TryParseMode(request.Mode, out SwitchMode? mode))
        {
            return RuleViolationMapper.Invalid("Käyttötapa on tv tai kasikonsoli.");
        }

        Result<BookingView> booking = request.StationCode is null && request.Start is null && request.Mode is null && end is not null
            ? await extend.Execute(new ExtendBookingCommand(id, end.Value), cancellationToken)
            : await move.Execute(new MoveBookingCommand(id, request.StationCode, start, end, mode), cancellationToken);
        return RuleViolationMapper.Respond(booking, view => Ok(BookingResponse.From(view)));
    }

    /// <summary>
    /// Omat tulevat ja käynnissä olevat varaukset sivutettuna (spec 004 kriteeri 17).
    /// </summary>
    /// <param name="sivu">Sivu, alkaa 1:stä.</param>
    /// <param name="koko">Sivun koko, enintään 100.</param>
    /// <param name="useCase">Omat varaukset.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja sivu varauksia.</returns>
    [ProducesResponseType<PageResponse<BookingResponse>>(StatusCodes.Status200OK)]
    [HttpGet("omat")]
    public async Task<IActionResult> Own([FromQuery] int? sivu, [FromQuery] int? koko, [FromServices] ListOwnBookings useCase, CancellationToken cancellationToken)
    {
        Result<Page<BookingView>> page = await useCase.Execute(new ListOwnBookingsQuery(sivu ?? 1, koko ?? Wire.DefaultPageSize), cancellationToken);
        return RuleViolationMapper.Respond(page, value => Ok(new PageResponse<BookingResponse>(
            value.Items.Select(BookingResponse.From).ToList(), value.PageNumber, value.PageSize, value.Total)));
    }

    private static bool TryInstant(string value, out DateTimeOffset? instant)
    {
        bool parsed = Wire.TryParseInstant(value, out DateTimeOffset parsedInstant);
        instant = parsed ? parsedInstant : null;
        return parsed;
    }
}
