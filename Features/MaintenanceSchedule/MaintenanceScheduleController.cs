using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using toir_api.Common;
using toir_api.Models;

namespace toir_api.Features.MaintenanceSchedule;

public record CreateScheduleDto(int EquipmentId, int MaintenanceTypeId, DateOnly PlannedDate, int? CrewId);

[ApiController]
[Route("api/schedule")]
[Authorize]
public class MaintenanceScheduleController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int? workshopId,
        [FromQuery] int? equipmentId,
        [FromQuery] string? status,
        [FromQuery] bool onlyOverdue = false,
        [FromQuery] int? upcomingDays = null,
        CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var query = from s in db.MaintenanceSchedules.AsNoTracking()
                    join e in db.Equipments.AsNoTracking() on s.EquipmentId equals e.Id
                    join mt in db.MaintenanceTypes.AsNoTracking() on s.MaintenanceTypeId equals mt.Id
                    join c in db.Crews.AsNoTracking() on s.CrewId equals c.Id into cj
                    from crew in cj.DefaultIfEmpty()
                    select new { s, e, mt, crew };

        if (User.GetRole() == "мастер")
            query = query.Where(x => x.e.WorkshopId == User.GetWorkshopId());
        else if (workshopId.HasValue)
            query = query.Where(x => x.e.WorkshopId == workshopId.Value);

        if (equipmentId.HasValue) query = query.Where(x => x.s.EquipmentId == equipmentId.Value);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.s.Status == status);

        if (onlyOverdue)
            query = query.Where(x => x.s.PlannedDate < today && x.s.Status != "выполнено" && x.s.Status != "отменено");

        if (upcomingDays.HasValue)
        {
            var limit = today.AddDays(upcomingDays.Value);
            query = query.Where(x => x.s.PlannedDate >= today && x.s.PlannedDate <= limit && x.s.Status != "выполнено");
        }

        var items = await query
            .OrderBy(x => x.s.PlannedDate)
            .Select(x => new
            {
                x.s.Id,
                x.s.EquipmentId,
                EquipmentName = x.e.Name,
                EquipmentInventory = x.e.InventoryNumber,
                x.e.WorkshopId,
                x.s.MaintenanceTypeId,
                MaintenanceCode = x.mt.Code,
                MaintenanceName = x.mt.Name,
                x.s.PlannedDate,
                IsOverdue = x.s.PlannedDate < today && x.s.Status != "выполнено" && x.s.Status != "отменено",
                x.s.Status,
                x.s.CrewId,
                CrewName = x.crew != null ? x.crew.Name : null
            })
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpPost]
    [Authorize(Roles = "администратор,инженер,мастер")]
    public async Task<IActionResult> Create([FromBody] CreateScheduleDto dto, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var item = new toir_api.Models.MaintenanceSchedule
        {
            EquipmentId = dto.EquipmentId,
            MaintenanceTypeId = dto.MaintenanceTypeId,
            PlannedDate = dto.PlannedDate,
            CrewId = dto.CrewId,
            Status = dto.CrewId.HasValue ? "назначено" : "запланировано",
            CreatedBy = userId,
            UpdatedBy = userId
        };

        db.MaintenanceSchedules.Add(item);
        await db.SaveChangesAsync(ct);
        return Created("", new { item.Id, item.Status });
    }

    [HttpPost("{id:int}/create-work-order")]
    [Authorize(Roles = "администратор,инженер,мастер")]
    public async Task<IActionResult> CreateWorkOrderFromSchedule(int id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var sched = await db.MaintenanceSchedules.FindAsync([id], ct)
            ?? throw new KeyNotFoundException("Запись графика ТО не найдена.");

        var mType = await db.MaintenanceTypes.FindAsync([sched.MaintenanceTypeId], ct);

        var plannedStart = sched.PlannedDate.ToDateTime(new TimeOnly(8, 0), DateTimeKind.Utc);
        var plannedEnd = plannedStart.AddHours((double)(mType?.DurationHours ?? 4));

        var wo = new WorkOrder
        {
            Type = "плановая",
            Priority = "средний",
            Status = sched.CrewId.HasValue ? "назначена" : "создана",
            Description = $"Плановое ТО по графику: {mType?.Code} ({mType?.Name})",
            EquipmentId = sched.EquipmentId,
            MasterId = userId,
            CrewId = sched.CrewId,
            ScheduleId = sched.Id,
            MaintenanceTypeId = sched.MaintenanceTypeId,
            PlannedStart = sched.CrewId.HasValue ? plannedStart : null,
            PlannedEnd = sched.CrewId.HasValue ? plannedEnd : null,
            CreatedBy = userId,
            UpdatedBy = userId
        };

        db.WorkOrders.Add(wo);
        sched.Status = "выполняется";
        sched.UpdatedBy = userId;

        await db.SaveChangesAsync(ct);
        return Created("", new { wo.Id, wo.Number, wo.Status });
    }
}