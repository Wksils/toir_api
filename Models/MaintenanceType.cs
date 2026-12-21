using System;
using System.Collections.Generic;

namespace toir_api.Models;

public partial class MaintenanceType
{
    public int Id { get; set; }

    public string Code { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public int? PeriodDays { get; set; }

    public int? PeriodHours { get; set; }

    public decimal DurationHours { get; set; }

    public bool RequiresStop { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<MaintenanceSchedule> MaintenanceSchedules { get; set; } = new List<MaintenanceSchedule>();

    public virtual ICollection<WorkOrder> WorkOrders { get; set; } = new List<WorkOrder>();
}
