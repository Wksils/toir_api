using System;
using System.Collections.Generic;

namespace toir_api.Models;

public partial class WorkOrder
{
    public int Id { get; set; }

    public string Number { get; set; } = null!;

    public string Type { get; set; } = null!;

    public string Priority { get; set; } = null!;

    public string Status { get; set; } = null!;

    public string Description { get; set; } = null!;

    public string? FailureReason { get; set; }

    public int EquipmentId { get; set; }

    public int MasterId { get; set; }

    public int? CrewId { get; set; }

    public int? ScheduleId { get; set; }

    public int? MaintenanceTypeId { get; set; }

    public DateTime? PlannedStart { get; set; }

    public DateTime? PlannedEnd { get; set; }

    public DateTime? ActualStart { get; set; }

    public DateTime? ActualEnd { get; set; }

    public string? CompletionReport { get; set; }

    public decimal? DowntimeHours { get; set; }

    public int CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; }

    public int UpdatedBy { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual User CreatedByNavigation { get; set; } = null!;

    public virtual Crew? Crew { get; set; }

    public virtual Equipment Equipment { get; set; } = null!;

    public virtual MaintenanceType? MaintenanceType { get; set; }

    public virtual User Master { get; set; } = null!;

    public virtual MaintenanceSchedule? Schedule { get; set; }

    public virtual User UpdatedByNavigation { get; set; } = null!;

    public virtual ICollection<WorkOrderMaterial> WorkOrderMaterials { get; set; } = new List<WorkOrderMaterial>();
}
