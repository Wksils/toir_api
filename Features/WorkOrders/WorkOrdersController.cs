using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using toir_api.Common;
using toir_api.Models;

namespace ToirProf.Api.Features.WorkOrders;

public record CreateWorkOrderDto(
    string Type,         
    string Priority,      
    string Description,
    string? FailureReason,
    int EquipmentId,
    int? CrewId,
    int? MaintenanceTypeId,
    DateTime? PlannedStart,
    DateTime? PlannedEnd);

public record AssignCrewDto(int CrewId, DateTime PlannedStart, DateTime PlannedEnd);

public record MaterialUsageItem(int MaterialId, decimal Quantity);

public record CompleteWorkOrderDto(
    string CompletionReport,
    List<MaterialUsageItem>? Materials);

[ApiController]
[Route("api/work-orders")]
[Authorize]
public class WorkOrdersController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? status,
        [FromQuery] string? priority,
        [FromQuery] string? type,
        [FromQuery] int? equipmentId,
        [FromQuery] int? crewId,
        [FromQuery] int? workshopId,
        CancellationToken ct)
    {
        var query = from w in db.WorkOrders.AsNoTracking()
                    join e in db.Equipments.AsNoTracking() on w.EquipmentId equals e.Id
                    join c in db.Crews.AsNoTracking() on w.CrewId equals c.Id into crewJoin
                    from crew in crewJoin.DefaultIfEmpty()
                    select new { w, e, crew };

        var role = User.GetRole();
        if (role == "мастер")
            query = query.Where(x => x.e.WorkshopId == User.GetWorkshopId());
        else if (role == "член бригады")
            query = query.Where(x => x.w.CrewId == User.GetCrewId());
        else if (workshopId.HasValue)
            query = query.Where(x => x.e.WorkshopId == workshopId.Value);

        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.w.Status == status);
        if (!string.IsNullOrWhiteSpace(priority)) query = query.Where(x => x.w.Priority == priority);
        if (!string.IsNullOrWhiteSpace(type)) query = query.Where(x => x.w.Type == type);
        if (equipmentId.HasValue) query = query.Where(x => x.w.EquipmentId == equipmentId.Value);
        if (crewId.HasValue) query = query.Where(x => x.w.CrewId == crewId.Value);

        var list = await query
            .OrderByDescending(x => x.w.CreatedAt)
            .Select(x => new
            {
                x.w.Id,
                x.w.Number,
                x.w.Type,
                x.w.Priority,
                x.w.Status,
                x.w.Description,
                x.w.EquipmentId,
                EquipmentName = x.e.Name,
                EquipmentInventory = x.e.InventoryNumber,
                x.e.WorkshopId,
                x.w.CrewId,
                CrewName = x.crew != null ? x.crew.Name : null,
                x.w.PlannedStart,
                x.w.PlannedEnd,
                x.w.ActualStart,
                x.w.ActualEnd,
                x.w.DowntimeHours,
                x.w.CreatedAt
            })
            .ToListAsync(ct);

        return Ok(list);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var wo = await db.WorkOrders.AsNoTracking().FirstOrDefaultAsync(w => w.Id == id, ct)
            ?? throw new KeyNotFoundException($"Заявка ID {id} не найдена.");

        var eq = await db.Equipments.AsNoTracking().FirstOrDefaultAsync(e => e.Id == wo.EquipmentId, ct);
        var materials = await (from wm in db.WorkOrderMaterials.AsNoTracking()
                               join m in db.Materials.AsNoTracking() on wm.MaterialId equals m.Id
                               where wm.WorkOrderId == id
                               select new
                               {
                                   wm.Id,
                                   wm.MaterialId,
                                   m.Name,
                                   m.Unit,
                                   wm.Quantity,
                                   wm.UnitPrice,
                                   Total = wm.Quantity * wm.UnitPrice,
                                   wm.WrittenOffAt
                               }).ToListAsync(ct);

        var history = await db.AuditLogs.AsNoTracking()
            .Where(a => a.EntityType == "work_order" && a.EntityId == id)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(ct);

        return Ok(new { workOrder = wo, equipment = eq, materials, timeline = history });
    }

    [HttpPost]
    [Authorize(Roles = "администратор,инженер,мастер")]
    public async Task<IActionResult> Create([FromBody] CreateWorkOrderDto dto, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var eq = await db.Equipments.FirstOrDefaultAsync(e => e.Id == dto.EquipmentId, ct)
            ?? throw new KeyNotFoundException("Указанное оборудование не найдено.");

        if (eq.Status == "выведено из эксплуатации")
            throw new InvalidOperationException("Нельзя создать заявку на списанное оборудование.");

        if (User.GetRole() == "мастер" && eq.WorkshopId != User.GetWorkshopId())
            throw new ForbiddenException("Мастер может создавать заявки только для оборудования своего цеха.");

        var wo = new WorkOrder
        {
            Type = dto.Type,
            Priority = dto.Priority,
            Status = dto.CrewId.HasValue ? "назначена" : "создана",
            Description = dto.Description.Trim(),
            FailureReason = dto.FailureReason?.Trim(),
            EquipmentId = dto.EquipmentId,
            MasterId = userId,
            CrewId = dto.CrewId,
            MaintenanceTypeId = dto.MaintenanceTypeId,
            PlannedStart = dto.PlannedStart?.ToUniversalTime(),
            PlannedEnd = dto.PlannedEnd?.ToUniversalTime(),
            CreatedBy = userId,
            UpdatedBy = userId
        };

        db.WorkOrders.Add(wo);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = wo.Id }, new { wo.Id, wo.Number, wo.Status });
    }

    [HttpPost("{id:int}/assign")]
    [Authorize(Roles = "администратор,инженер,мастер")]
    public async Task<IActionResult> AssignCrew(int id, [FromBody] AssignCrewDto dto, CancellationToken ct)
    {
        var wo = await db.WorkOrders.FindAsync([id], ct)
            ?? throw new KeyNotFoundException("Заявка не найдена.");

        await EnsureWorkshopAccessAsync(wo.EquipmentId, ct);

        var start = dto.PlannedStart.ToUniversalTime();
        var end = dto.PlannedEnd.ToUniversalTime();

        var isBusy = await db.WorkOrders.AnyAsync(w =>
            w.Id != id &&
            w.CrewId == dto.CrewId &&
            w.Status != "закрыта" && w.Status != "отменена" &&
            w.PlannedStart < end && w.PlannedEnd > start, ct);

        if (isBusy)
            throw new InvalidOperationException("Выбранная бригада уже занята на другой заявке в этот период.");

        wo.CrewId = dto.CrewId;
        wo.PlannedStart = start;
        wo.PlannedEnd = end;
        wo.Status = "назначена";
        wo.UpdatedBy = User.GetUserId();

        await db.SaveChangesAsync(ct);
        return Ok(new { wo.Id, wo.Status, wo.CrewId });
    }

    [HttpPost("{id:int}/start")]
    [Authorize(Roles = "администратор,инженер,мастер,член бригады")]
    public async Task<IActionResult> StartWork(int id, CancellationToken ct)
    {
        var wo = await db.WorkOrders.FindAsync([id], ct)
            ?? throw new KeyNotFoundException("Заявка не найдена.");

        await EnsureWorkshopAccessAsync(wo.EquipmentId, ct); 
        wo.Status = "в работе";
        wo.UpdatedBy = User.GetUserId();

        var eq = await db.Equipments.FindAsync([wo.EquipmentId], ct);
        if (eq is not null && eq.Status == "в работе")
            eq.Status = "в ремонте";

        await db.SaveChangesAsync(ct);
        return Ok(new { wo.Id, wo.Status, wo.ActualStart });
    }

    [HttpPost("{id:int}/complete")]
    [Authorize(Roles = "администратор,инженер,мастер,член бригады")]
    public async Task<IActionResult> CompleteWork(int id, [FromBody] CompleteWorkOrderDto dto, CancellationToken ct)
    {
        var userId = User.GetUserId();
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var wo = await db.WorkOrders.FindAsync([id], ct)
            ?? throw new KeyNotFoundException("Заявка не найдена.");

        if (dto.Materials is { Count: > 0 })
        {
            foreach (var item in dto.Materials)
            {
                var mat = await db.Materials.FindAsync([item.MaterialId], ct)
                    ?? throw new KeyNotFoundException($"Материал ID {item.MaterialId} не найден.");

                if (mat.StockQty < item.Quantity)
                    throw new InvalidOperationException($"Недостаточно материала «{mat.Name}» на складе (остаток: {mat.StockQty} {mat.Unit}).");

                mat.StockQty -= item.Quantity;

                db.WorkOrderMaterials.Add(new WorkOrderMaterial
                {
                    WorkOrderId = wo.Id,
                    MaterialId = mat.Id,
                    Quantity = item.Quantity,
                    UnitPrice = mat.UnitPrice,
                    WrittenOffAt = DateTime.UtcNow,
                    WrittenOffBy = userId
                });
            }
        }

        wo.CompletionReport = dto.CompletionReport.Trim();
        wo.Status = "выполнена";
        wo.ActualEnd = DateTime.UtcNow;
        wo.UpdatedBy = userId;

        if (wo.ActualStart.HasValue)
            wo.DowntimeHours = Math.Round((decimal)(wo.ActualEnd.Value - wo.ActualStart.Value).TotalHours, 2);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return Ok(new { wo.Id, wo.Status, wo.ActualEnd, wo.DowntimeHours });
    }

    [HttpPost("{id:int}/close")]
    [Authorize(Roles = "администратор,инженер,мастер")]
    public async Task<IActionResult> CloseWork(int id, CancellationToken ct)
    {
        var wo = await db.WorkOrders.FindAsync([id], ct)
        ?? throw new KeyNotFoundException("Заявка не найдена.");
        await EnsureWorkshopAccessAsync(wo.EquipmentId, ct);
        wo.Status = "закрыта";
        wo.UpdatedBy = User.GetUserId();
        var eq = await db.Equipments.FindAsync([wo.EquipmentId], ct);
        if (eq is not null && eq.Status == "в ремонте")
            eq.Status = "в работе";
        if (wo.ScheduleId.HasValue)
        {
            var sched = await db.MaintenanceSchedules.FindAsync([wo.ScheduleId.Value], ct);
            if (sched is not null)
                sched.Status = "выполнено";
        }
        await db.SaveChangesAsync(ct);
        return Ok(new { wo.Id, wo.Status });
    }
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "администратор,инженер,мастер")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var wo = await db.WorkOrders.FindAsync([id], ct)
        ?? throw new KeyNotFoundException("Заявка не найдена.");
        await EnsureWorkshopAccessAsync(wo.EquipmentId, ct);
        if (wo.Status != "создана")
            throw new InvalidOperationException("Удалить можно только заявку в статусе «создана».");
        db.WorkOrders.Remove(wo);
        await db.SaveChangesAsync(ct);
        return Ok(new { deleted = true });
    }

    private async Task EnsureWorkshopAccessAsync(int equipmentId, CancellationToken ct)
    {
        if (User.GetRole() != "мастер") return;

        var workshopId = await db.Equipments
            .Where(e => e.Id == equipmentId)
            .Select(e => e.WorkshopId)
            .FirstOrDefaultAsync(ct);

        if (workshopId != User.GetWorkshopId())
            throw new ForbiddenException("Мастер может управлять заявками только своего цеха.");
    }
}