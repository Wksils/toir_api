using System;
using System.Collections.Generic;

namespace toir_api.Models;

public partial class Material
{
    public int Id { get; set; }

    public string Code { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string Unit { get; set; } = null!;

    public decimal StockQty { get; set; }

    public decimal MinStock { get; set; }

    public string? StorageLocation { get; set; }

    public decimal UnitPrice { get; set; }

    public int? SupplierId { get; set; }

    public bool IsActive { get; set; }

    public virtual Supplier? Supplier { get; set; }

    public virtual ICollection<WorkOrderMaterial> WorkOrderMaterials { get; set; } = new List<WorkOrderMaterial>();
}
