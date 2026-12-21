using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using toir_api.Models;

namespace toir_api.Features.Lookups;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LookupsController(AppDbContext db) : ControllerBase
{
    [HttpGet("workshops")]
    public async Task<IActionResult> GetWorkshops(CancellationToken ct)
        => Ok(await db.Workshops.AsNoTracking().OrderBy(w => w.Name).ToListAsync(ct));

    [HttpGet("crews")]
    public async Task<IActionResult> GetCrews([FromQuery] int? workshopId, CancellationToken ct)
    {
        var q = db.Crews.AsNoTracking().Where(c => c.IsActive);
        if (workshopId.HasValue) q = q.Where(c => c.WorkshopId == workshopId.Value || c.WorkshopId == null);
        return Ok(await q.OrderBy(c => c.Name).ToListAsync(ct));
    }

    [HttpGet("maintenance-types")]
    public async Task<IActionResult> GetMaintenanceTypes(CancellationToken ct)
        => Ok(await db.MaintenanceTypes.AsNoTracking().Where(m => m.IsActive).OrderBy(m => m.Code).ToListAsync(ct));

    [HttpGet("materials")]
    public async Task<IActionResult> GetMaterials(CancellationToken ct)
        => Ok(await db.Materials.AsNoTracking().Where(m => m.IsActive).OrderBy(m => m.Name).ToListAsync(ct));
}