using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using toir_api.Common;
using toir_api.Models;

namespace ToirProf.Api.Features.Equipment;

public record CreateEquipmentDto(
    string InventoryNumber,
    string Name,
    string Model,
    string SerialNumber,
    DateOnly CommissionedAt,
    DateOnly? PutIntoWorkAt,
    int? ManufacturerId,
    DateOnly? WarrantyUntil,
    string? PassportUrl,
    int WorkshopId,
    string Status = "в работе");

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EquipmentController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int? workshopId,
        [FromQuery] string? status,
        [FromQuery] string? search,
        CancellationToken ct)
    {
        var query = from e in db.Equipments.AsNoTracking()
                    join w in db.Workshops.AsNoTracking() on e.WorkshopId equals w.Id
                    join m in db.Manufacturers.AsNoTracking() on e.ManufacturerId equals m.Id into mj
                    from manuf in mj.DefaultIfEmpty()
                    select new { e, w, manuf };

        if (User.GetRole() == "мастер")
        {
            var myWorkshop = User.GetWorkshopId() ?? throw new ForbiddenException("У мастера не указан цех.");
            query = query.Where(x => x.e.WorkshopId == myWorkshop);
        }
        else if (workshopId.HasValue)
        {
            query = query.Where(x => x.e.WorkshopId == workshopId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(x => x.e.Status == status);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(x =>
                x.e.InventoryNumber.ToLower().Contains(s) ||
                x.e.Name.ToLower().Contains(s) ||
                x.e.Model.ToLower().Contains(s));
        }

        var items = await query
            .OrderBy(x => x.e.InventoryNumber)
            .Select(x => new
            {
                x.e.Id,
                x.e.InventoryNumber,
                x.e.Name,
                x.e.Model,
                x.e.SerialNumber,
                x.e.Status,
                x.e.CommissionedAt,
                x.e.PutIntoWorkAt,
                x.e.WarrantyUntil,
                x.e.WorkshopId,
                WorkshopName = x.w.Name,
                ManufacturerName = x.manuf != null ? x.manuf.Name : null
            })
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var eq = await db.Equipments
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new KeyNotFoundException($"Оборудование с ID {id} не найдено.");

        if (User.GetRole() == "мастер" && eq.WorkshopId != User.GetWorkshopId())
            throw new ForbiddenException("Нет доступа к оборудованию другого цеха.");

        var workshop = await db.Workshops.AsNoTracking().FirstOrDefaultAsync(w => w.Id == eq.WorkshopId, ct);
        var manuf = eq.ManufacturerId.HasValue
            ? await db.Manufacturers.AsNoTracking().FirstOrDefaultAsync(m => m.Id == eq.ManufacturerId.Value, ct)
            : null;

        var statusHistory = await db.EquipmentStatusHistories
            .AsNoTracking()
            .Where(h => h.EquipmentId == id)
            .OrderByDescending(h => h.StartedAt)
            .ToListAsync(ct);

        var workOrders = await db.WorkOrders
            .AsNoTracking()
            .Where(w => w.EquipmentId == id)
            .OrderByDescending(w => w.CreatedAt)
            .ToListAsync(ct);

        return Ok(new
        {
            eq.Id,
            eq.InventoryNumber,
            eq.Name,
            eq.Model,
            eq.SerialNumber,
            eq.Status,
            eq.CommissionedAt,
            eq.PutIntoWorkAt,
            eq.WarrantyUntil,
            eq.PassportUrl,
            eq.WorkshopId,
            WorkshopName = workshop?.Name,
            ManufacturerName = manuf?.Name,
            StatusHistory = statusHistory,
            WorkOrders = workOrders
        });
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetStatusSummary([FromQuery] int? workshopId, CancellationToken ct)
    {
        var query = db.Equipments.AsNoTracking();

        if (User.GetRole() == "мастер")
            query = query.Where(e => e.WorkshopId == User.GetWorkshopId());
        else if (workshopId.HasValue)
            query = query.Where(e => e.WorkshopId == workshopId.Value);

        var summary = await query
            .GroupBy(e => e.Status)
            .Select(g => new { status = g.Key, count = g.Count() })
            .ToListAsync(ct);

        return Ok(summary);
    }

    [HttpPost]
    [Authorize(Roles = "администратор,инженер,мастер")]
    public async Task<IActionResult> Create([FromBody] CreateEquipmentDto dto, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var targetWorkshopId = User.GetRole() == "мастер"
            ? User.GetWorkshopId() ?? throw new ForbiddenException("Не задан цех мастера")
            : dto.WorkshopId;

        var entity = new toir_api.Models.Equipment
        {
            InventoryNumber = dto.InventoryNumber.Trim(),
            Name = dto.Name.Trim(),
            Model = dto.Model.Trim(),
            SerialNumber = dto.SerialNumber.Trim(),
            CommissionedAt = dto.CommissionedAt,
            PutIntoWorkAt = dto.PutIntoWorkAt,
            ManufacturerId = dto.ManufacturerId,
            WarrantyUntil = dto.WarrantyUntil,
            PassportUrl = dto.PassportUrl,
            WorkshopId = targetWorkshopId,
            Status = dto.Status,
            CreatedBy = userId,
            UpdatedBy = userId
        };

        db.Equipments.Add(entity);
        await db.SaveChangesAsync(ct);

        db.EquipmentStatusHistories.Add(new EquipmentStatusHistory
        {
            EquipmentId = entity.Id,
            Status = entity.Status,
            StartedAt = DateTime.UtcNow,
            ChangedBy = userId
        });
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, new { entity.Id, entity.InventoryNumber });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "администратор,инженер,мастер")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var eq = await db.Equipments.FindAsync([id], ct)
            ?? throw new KeyNotFoundException("Оборудование не найдено.");

        if (User.GetRole() == "мастер" && eq.WorkshopId != User.GetWorkshopId())
            throw new ForbiddenException("Нельзя удалить оборудование чужого цеха.");

        db.Equipments.Remove(eq);
        await db.SaveChangesAsync(ct);

        return Ok(new { deleted = true });
    }
}
