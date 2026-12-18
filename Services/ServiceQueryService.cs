using Microsoft.EntityFrameworkCore;
using VeterinerKlinikTakip.Data;
using VeterinerKlinikTakip.Dtos;

namespace VeterinerKlinikTakip.Services;

public class ServiceQueryService
{
    private readonly ApplicationDbContext _context;

    public ServiceQueryService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<ServiceDto>> GetServicesAsync()
    {
        return await _context.Services
            .AsNoTracking()
            .Where(service => service.IsActive)
            .OrderBy(service => service.Name)
            .Select(service => new ServiceDto(
                service.Id,
                service.Name,
                service.DurationMinutes,
                service.Price))
            .ToListAsync();
    }

    public async Task<ServiceDto?> GetServiceByIdAsync(int id)
    {
        return await _context.Services
            .AsNoTracking()
            .Where(service => service.Id == id && service.IsActive)
            .Select(service => new ServiceDto(
                service.Id,
                service.Name,
                service.DurationMinutes,
                service.Price))
            .FirstOrDefaultAsync();
    }
}