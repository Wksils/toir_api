using System;
using System.Collections.Generic;

namespace toir_api.Models;

public partial class User
{
    public int Id { get; set; }

    public string FirstName { get; set; } = null!;

    public string? MiddleName { get; set; }

    public string LastName { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public string Role { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string Phone { get; set; } = null!;

    public DateTime RegisteredAt { get; set; }

    public bool IsActive { get; set; }

    public int? CrewId { get; set; }

    public int? WorkshopId { get; set; }

    public virtual ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();

    public virtual Crew? Crew { get; set; }

    public virtual ICollection<Equipment> EquipmentCreatedByNavigations { get; set; } = new List<Equipment>();

    public virtual ICollection<EquipmentStatusHistory> EquipmentStatusHistories { get; set; } = new List<EquipmentStatusHistory>();

    public virtual ICollection<Equipment> EquipmentUpdatedByNavigations { get; set; } = new List<Equipment>();

    public virtual ICollection<MaintenanceSchedule> MaintenanceScheduleCreatedByNavigations { get; set; } = new List<MaintenanceSchedule>();

    public virtual ICollection<MaintenanceSchedule> MaintenanceScheduleUpdatedByNavigations { get; set; } = new List<MaintenanceSchedule>();

    public virtual ICollection<WorkOrder> WorkOrderCreatedByNavigations { get; set; } = new List<WorkOrder>();

    public virtual ICollection<WorkOrder> WorkOrderMasters { get; set; } = new List<WorkOrder>();

    public virtual ICollection<WorkOrderMaterial> WorkOrderMaterials { get; set; } = new List<WorkOrderMaterial>();

    public virtual ICollection<WorkOrder> WorkOrderUpdatedByNavigations { get; set; } = new List<WorkOrder>();

    public virtual Workshop? Workshop { get; set; }
}
