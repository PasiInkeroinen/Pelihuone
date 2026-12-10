using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using Pelihuone.Api.Contracts;
using Pelihuone.Api.Errors;
using Pelihuone.Application.Content;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Api.Controllers;

/// <summary>
/// Kuvat tilasta ja pohjapiirros (rajapinta.md, Sisältö; spec 013, ADR 0008). Ei sääntöjä.
/// </summary>
[ProducesResponseType<ErrorResponse>(StatusCodes.Status422UnprocessableEntity)]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
[ApiController]
[Route("api/v1/kuvat")]
public sealed class ImagesController : ControllerBase
{
    // Pyynnön raja on väljempi kuin kuvan enimmäiskoko, jotta liian suuri kuva saa sääntövirheen kuva-liian-suuri eikä katkaistua yhteyttä.
    private const long RequestLimitBytes = 16 * 1024 * 1024;

    /// <summary>
    /// Listaa kuvien tiedot ilman tavuja.
    /// </summary>
    /// <param name="laji">Laji: <c>tila</c> tai <c>pohjapiirros</c>; puuttuva on kaikki.</param>
    /// <param name="useCase">Listaa kuvat.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja kuvat.</returns>
    [ProducesResponseType<List<ImageResponse>>(StatusCodes.Status200OK)]
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> List([FromQuery] string? laji, [FromServices] ListImages useCase, CancellationToken cancellationToken)
    {
        ImageKind? kind = null;
        if (laji is not null)
        {
            if (!Wire.TryParseImageKind(laji, out ImageKind parsed))
            {
                return RuleViolationMapper.Invalid("Laji on tila tai pohjapiirros.");
            }

            kind = parsed;
        }

        Result<IReadOnlyList<RoomImageView>> images = await useCase.Execute(new ListImagesQuery(kind), cancellationToken);
        return RuleViolationMapper.Respond(images, list => Ok(list.Select(ImageResponse.From).ToList()));
    }

    /// <summary>
    /// Jakaa kuvan tavut. Kuva ei muutu, joten välimuisti saa pitää sen pitkään.
    /// </summary>
    /// <param name="id">Kuvan tunniste.</param>
    /// <param name="useCase">Hae kuva.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>200 ja kuva tai 404.</returns>
    [ProducesResponseType(StatusCodes.Status200OK)]
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> Get(Guid id, [FromServices] GetImage useCase, CancellationToken cancellationToken)
    {
        Result<ImageContent> image = await useCase.Execute(new GetImageQuery(id), cancellationToken);
        return RuleViolationMapper.Respond(image, content =>
        {
            Response.Headers[HeaderNames.CacheControl] = "public, max-age=31536000, immutable";
            Response.Headers[HeaderNames.XContentTypeOptions] = "nosniff";
            return File(content.Data, content.ContentType, lastModified: null, entityTag: new EntityTagHeaderValue($"\"{content.Id:N}\""));
        });
    }

    /// <summary>
    /// Lataa kuvan tilasta tai pohjapiirroksen.
    /// </summary>
    /// <param name="tiedosto">Kuvatiedosto.</param>
    /// <param name="laji">Laji: <c>tila</c> tai <c>pohjapiirros</c>.</param>
    /// <param name="kuvateksti">Kuvateksti.</param>
    /// <param name="useCase">Lataa kuva.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>201 ja kuvan tiedot tai sääntövirhe.</returns>
    [ProducesResponseType<ImageResponse>(StatusCodes.Status201Created)]
    [HttpPost]
    [Authorize]
    [RequestSizeLimit(RequestLimitBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = RequestLimitBytes)]
    public async Task<IActionResult> Upload(IFormFile? tiedosto, [FromForm] string? laji, [FromForm] string? kuvateksti, [FromServices] UploadImage useCase, CancellationToken cancellationToken)
    {
        if (tiedosto is null || !Wire.TryParseImageKind(laji, out ImageKind kind))
        {
            return RuleViolationMapper.Invalid("Anna tiedosto ja laji (tila tai pohjapiirros).");
        }

        using MemoryStream buffer = new();
        await tiedosto.CopyToAsync(buffer, cancellationToken);
        Result<RoomImageView> image = await useCase.Execute(new UploadImageCommand(kind, buffer.ToArray(), kuvateksti), cancellationToken);
        return RuleViolationMapper.Respond(image, view => Created($"/api/v1/kuvat/{view.Id}", ImageResponse.From(view)));
    }

    /// <summary>
    /// Poistaa kuvan.
    /// </summary>
    /// <param name="id">Kuvan tunniste.</param>
    /// <param name="useCase">Poista kuva.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>204 tai sääntövirhe.</returns>
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [HttpDelete("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> Remove(Guid id, [FromServices] RemoveImage useCase, CancellationToken cancellationToken) =>
        RuleViolationMapper.Respond(await useCase.Execute(new RemoveImageCommand(id), cancellationToken), _ => NoContent());
}
