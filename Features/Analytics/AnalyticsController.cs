using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using toir_api.Models;

namespace toir_api.Features.Analytics;

public record WorkshopReportRow(string BlockName, string Metric, decimal Val);

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AnalyticsController(AppDbContext db) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard([FromQuery] int? workshopId, CancellationToken ct)
    {
        var eqQuery = db.Equipments.AsNoTracking();
        var woQuery = db.WorkOrders.AsNoTracking();

        if (workshopId.HasValue)
        {
            eqQuery = eqQuery.Where(e => e.WorkshopId == workshopId.Value);
            woQuery = woQuery.Where(w => db.Equipments.Any(e => e.Id == w.EquipmentId && e.WorkshopId == workshopId.Value));
        }

        var eqByStatus = await eqQuery.GroupBy(e => e.Status)
            .Select(g => new { status = g.Key, count = g.Count() }).ToListAsync(ct);

        var woByStatus = await woQuery.GroupBy(w => w.Status)
            .Select(g => new { status = g.Key, count = g.Count() }).ToListAsync(ct);

        var woByType = await woQuery.GroupBy(w => w.Type)
            .Select(g => new { type = g.Key, count = g.Count() }).ToListAsync(ct);

        var totalDowntime = await woQuery.SumAsync(w => w.DowntimeHours ?? 0, ct);

        return Ok(new
        {
            totalEquipment = eqByStatus.Sum(x => x.count),
            equipmentByStatus = eqByStatus,
            workOrdersByStatus = woByStatus,
            workOrdersByType = woByType,
            totalDowntimeHours = totalDowntime
        });
    }

    [HttpGet("equipment/{equipmentId:int}/downtime")]
    public async Task<IActionResult> GetEquipmentDowntime(
        int equipmentId,
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        CancellationToken ct)
    {
        var hours = await db.Database
            .SqlQueryRaw<decimal>("SELECT get_equipment_downtime_hours({0}, {1}, {2}) AS \"Value\"", equipmentId, from, to)
            .FirstAsync(ct);

        return Ok(new { equipmentId, from, to, downtimeHours = hours });
    }

    [HttpGet("equipment/{equipmentId:int}/next-maintenance/{typeId:int}")]
    public async Task<IActionResult> GetNextMaintenanceDate(int equipmentId, int typeId, CancellationToken ct)
    {
        var nextDate = await db.Database
            .SqlQueryRaw<DateOnly?>("SELECT next_maintenance_date({0}, {1}) AS \"Value\"", equipmentId, typeId)
            .FirstAsync(ct);

        return Ok(new { equipmentId, maintenanceTypeId = typeId, nextPlannedDate = nextDate });
    }

    [HttpGet("workshop-report")]
    public async Task<IActionResult> GetWorkshopReport(
        [FromQuery] int workshopId,
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        CancellationToken ct)
    {
        var rows = await db.Database
            .SqlQueryRaw<WorkshopReportRow>(
                "SELECT block_name AS \"BlockName\", metric AS \"Metric\", val AS \"Val\" FROM workshop_report({0}, {1}, {2})",
                workshopId, from, to)
            .ToListAsync(ct);

        return Ok(rows);
    }
}