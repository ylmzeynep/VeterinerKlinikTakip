using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikTakip.Dtos;
using VeterinerKlinikTakip.Services;

namespace VeterinerKlinikTakip.Controllers;

[ApiController]
[Route("api/appointments")]
[Authorize(Roles = "Admin,Member")]
public class AppointmentsApiController : ControllerBase
{
    private readonly AppointmentBookingService _bookingService;

    public AppointmentsApiController(
        AppointmentBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    [HttpGet("antiforgery-token")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult GetAntiforgeryToken(
        [FromServices] IAntiforgery antiforgery)
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);

        return Ok(new
        {
            requestToken = tokens.RequestToken
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [FromBody] AppointmentCreateDto dto)
    {
        if (dto.AppointmentDate == default ||
            dto.AppointmentDate.Kind != DateTimeKind.Unspecified)
        {
            return BadRequest(new
            {
                error = "Tarihi klinik yerel saatiyle, saat dilimi eklemeden giriniz."
            });
        }

        var result = await _bookingService.CreateAsync(
            dto.PetId,
            dto.VeterinarianId,
            dto.ServiceId,
            dto.AppointmentDate,
            User);

        if (!result.Success)
        {
            return BadRequest(new
            {
                error = result.Error
            });
        }

        return StatusCode(StatusCodes.Status201Created, new
        {
            appointmentId = result.AppointmentId,
            status = "Bekliyor"
        });
    }
}
