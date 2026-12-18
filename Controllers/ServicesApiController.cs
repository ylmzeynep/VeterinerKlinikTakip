using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikTakip.Dtos;
using VeterinerKlinikTakip.Services;

namespace VeterinerKlinikTakip.Controllers;

[ApiController]
[Route("api/services")]
public class ServicesApiController : ControllerBase
{
    private readonly ServiceQueryService _serviceQuery;

    public ServicesApiController(ServiceQueryService serviceQuery)
    {
        _serviceQuery = serviceQuery;
    }

    [HttpGet]
    public async Task<ActionResult<List<ServiceDto>>> GetAll()
    {
        var services = await _serviceQuery.GetServicesAsync();

        return Ok(services);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ServiceDto>> GetById(int id)
    {
        if (id <= 0)
        {
            return BadRequest("Geçerli bir hizmet ID giriniz.");
        }

        var service = await _serviceQuery.GetServiceByIdAsync(id);

        if (service == null)
        {
            return NotFound("Hizmet bulunamadı.");
        }

        return Ok(service);
    }
}