using System;
using System.Collections.Generic;

namespace toir_api.Models;

public partial class EquipmentStatusHistory
{
    public int Id { get; set; }

    public int EquipmentId { get; set; }

    public string Status { get; set; } = null!;

    public DateTime StartedAt { get; set; }

    public DateTime? EndedAt { get; set; }

    public int? ChangedBy { get; set; }

    public virtual User? ChangedByNavigation { get; set; }

    public virtual Equipment Equipment { get; set; } = null!;
}
