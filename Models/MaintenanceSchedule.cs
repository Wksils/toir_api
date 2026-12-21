using System;
using System.Collections.Generic;

namespace toir_api.Models;

public partial class MaintenanceSchedule
{
    public int Id { get; set; }

    public int EquipmentId { get; set; }

    public int MaintenanceTypeId { get; set; }

    public DateOnly PlannedDate { get; set; }

    public int? CrewId { get; set; }

    public string Status { get; set; } = null!;

    public string? CancelReason { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }

    public DateTime UpdatedAt { get; set; }

    public int UpdatedBy { get; set; }

    public virtual User CreatedByNavigation { get; set; } = null!;

    public virtual Crew? Crew { get; set; }

    public virtual Equipment Equipment { get; set; } = null!;

    public virtual MaintenanceType MaintenanceType { get; set; } = null!;

    public virtual User UpdatedByNavigation { get; set; } = null!;

    public virtual WorkOrder? WorkOrder { get; set; }
}
