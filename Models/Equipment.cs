using System;
using System.Collections.Generic;

namespace toir_api.Models;

public partial class Equipment
{
    public int Id { get; set; }

    public string InventoryNumber { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string Model { get; set; } = null!;

    public string SerialNumber { get; set; } = null!;

    public DateOnly CommissionedAt { get; set; }

    public DateOnly? PutIntoWorkAt { get; set; }

    public int? ManufacturerId { get; set; }

    public DateOnly? WarrantyUntil { get; set; }

    public string? PassportUrl { get; set; }

    public int WorkshopId { get; set; }

    public string Status { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }

    public DateTime UpdatedAt { get; set; }

    public int UpdatedBy { get; set; }

    public virtual User CreatedByNavigation { get; set; } = null!;

    public virtual EquipmentStatusHistory? EquipmentStatusHistory { get; set; }

    public virtual ICollection<MaintenanceSchedule> MaintenanceSchedules { get; set; } = new List<MaintenanceSchedule>();

    public virtual Manufacturer? Manufacturer { get; set; }

    public virtual User UpdatedByNavigation { get; set; } = null!;

    public virtual ICollection<WorkOrder> WorkOrders { get; set; } = new List<WorkOrder>();

    public virtual Workshop Workshop { get; set; } = null!;
}
