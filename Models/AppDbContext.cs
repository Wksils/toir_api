using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace toir_api.Models;

public partial class AppDbContext : DbContext
{
    public AppDbContext()
    {
    }

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AuditLog> AuditLogs { get; set; }

    public virtual DbSet<Crew> Crews { get; set; }

    public virtual DbSet<Equipment> Equipments { get; set; }

    public virtual DbSet<EquipmentStatusHistory> EquipmentStatusHistories { get; set; }

    public virtual DbSet<MaintenanceSchedule> MaintenanceSchedules { get; set; }

    public virtual DbSet<MaintenanceType> MaintenanceTypes { get; set; }

    public virtual DbSet<Manufacturer> Manufacturers { get; set; }

    public virtual DbSet<Material> Materials { get; set; }

    public virtual DbSet<Supplier> Suppliers { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<WorkOrder> WorkOrders { get; set; }

    public virtual DbSet<WorkOrderMaterial> WorkOrderMaterials { get; set; }

    public virtual DbSet<Workshop> Workshops { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseNpgsql("Host=localhost;Port=5432;Database=toir_prof;Username=postgres;Password=kapos");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("audit_logs_pkey");

            entity.ToTable("audit_logs");

            entity.HasIndex(e => e.CreatedAt, "ix_audit_created");

            entity.HasIndex(e => new { e.EntityType, e.EntityId }, "ix_audit_entity");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Action)
                .HasMaxLength(30)
                .HasColumnName("action");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("created_at");
            entity.Property(e => e.EntityId).HasColumnName("entity_id");
            entity.Property(e => e.EntityType)
                .HasMaxLength(50)
                .HasColumnName("entity_type");
            entity.Property(e => e.NewValue)
                .HasColumnType("jsonb")
                .HasColumnName("new_value");
            entity.Property(e => e.OldValue)
                .HasColumnType("jsonb")
                .HasColumnName("old_value");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.User).WithMany(p => p.AuditLogs)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("audit_logs_user_id_fkey");
        });

        modelBuilder.Entity<Crew>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("crew_pkey");

            entity.ToTable("crew");

            entity.HasIndex(e => e.Code, "crew_code_key").IsUnique();

            entity.HasIndex(e => e.Name, "crew_name_key").IsUnique();

            entity.HasIndex(e => e.WorkshopId, "ix_crew_workshop");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Code)
                .HasMaxLength(20)
                .HasColumnName("code");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("created_at");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasColumnName("is_active");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
            entity.Property(e => e.Specialization)
                .HasMaxLength(50)
                .HasColumnName("specialization");
            entity.Property(e => e.WorkshopId).HasColumnName("workshop_id");

            entity.HasOne(d => d.Workshop).WithMany(p => p.Crews)
                .HasForeignKey(d => d.WorkshopId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("crew_workshop_id_fkey");
        });

        modelBuilder.Entity<Equipment>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("equipments_pkey");

            entity.ToTable("equipments");

            entity.HasIndex(e => e.InventoryNumber, "equipments_inventory_number_key").IsUnique();

            entity.HasIndex(e => e.ManufacturerId, "ix_equipments_manuf");

            entity.HasIndex(e => e.Status, "ix_equipments_status");

            entity.HasIndex(e => e.WorkshopId, "ix_equipments_workshop");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CommissionedAt).HasColumnName("commissioned_at");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("created_at");
            entity.Property(e => e.CreatedBy).HasColumnName("created_by");
            entity.Property(e => e.InventoryNumber)
                .HasMaxLength(50)
                .HasColumnName("inventory_number");
            entity.Property(e => e.ManufacturerId).HasColumnName("manufacturer_id");
            entity.Property(e => e.Model)
                .HasMaxLength(100)
                .HasColumnName("model");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
            entity.Property(e => e.PassportUrl).HasColumnName("passport_url");
            entity.Property(e => e.PutIntoWorkAt).HasColumnName("put_into_work_at");
            entity.Property(e => e.SerialNumber)
                .HasMaxLength(100)
                .HasColumnName("serial_number");
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .HasDefaultValueSql("'в работе'::character varying")
                .HasColumnName("status");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("updated_at");
            entity.Property(e => e.UpdatedBy).HasColumnName("updated_by");
            entity.Property(e => e.WarrantyUntil).HasColumnName("warranty_until");
            entity.Property(e => e.WorkshopId).HasColumnName("workshop_id");

            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.EquipmentCreatedByNavigations)
                .HasForeignKey(d => d.CreatedBy)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("equipments_created_by_fkey");

            entity.HasOne(d => d.Manufacturer).WithMany(p => p.Equipment)
                .HasForeignKey(d => d.ManufacturerId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("equipments_manufacturer_id_fkey");

            entity.HasOne(d => d.UpdatedByNavigation).WithMany(p => p.EquipmentUpdatedByNavigations)
                .HasForeignKey(d => d.UpdatedBy)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("equipments_updated_by_fkey");

            entity.HasOne(d => d.Workshop).WithMany(p => p.Equipment)
                .HasForeignKey(d => d.WorkshopId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("equipments_workshop_id_fkey");
        });

        modelBuilder.Entity<EquipmentStatusHistory>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("equipment_status_history_pkey");

            entity.ToTable("equipment_status_history");

            entity.HasIndex(e => new { e.EquipmentId, e.StartedAt }, "ix_esh_equipment_period");

            entity.HasIndex(e => e.EquipmentId, "ux_esh_one_open")
                .IsUnique()
                .HasFilter("(ended_at IS NULL)");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.ChangedBy).HasColumnName("changed_by");
            entity.Property(e => e.EndedAt).HasColumnName("ended_at");
            entity.Property(e => e.EquipmentId).HasColumnName("equipment_id");
            entity.Property(e => e.StartedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("started_at");
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .HasColumnName("status");

            entity.HasOne(d => d.ChangedByNavigation).WithMany(p => p.EquipmentStatusHistories)
                .HasForeignKey(d => d.ChangedBy)
                .HasConstraintName("equipment_status_history_changed_by_fkey");

            entity.HasOne(d => d.Equipment).WithOne(p => p.EquipmentStatusHistory)
                .HasForeignKey<EquipmentStatusHistory>(d => d.EquipmentId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("equipment_status_history_equipment_id_fkey");
        });

        modelBuilder.Entity<MaintenanceSchedule>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("maintenance_schedule_pkey");

            entity.ToTable("maintenance_schedule");

            entity.HasIndex(e => e.PlannedDate, "ix_schedule_date");

            entity.HasIndex(e => e.EquipmentId, "ix_schedule_equipment");

            entity.HasIndex(e => e.Status, "ix_schedule_status");

            entity.HasIndex(e => new { e.EquipmentId, e.MaintenanceTypeId }, "ux_schedule_one_active")
                .IsUnique()
                .HasFilter("((status)::text = ANY ((ARRAY['запланировано'::character varying, 'назначено'::character varying, 'выполняется'::character varying])::text[]))");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CancelReason).HasColumnName("cancel_reason");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("created_at");
            entity.Property(e => e.CreatedBy).HasColumnName("created_by");
            entity.Property(e => e.CrewId).HasColumnName("crew_id");
            entity.Property(e => e.EquipmentId).HasColumnName("equipment_id");
            entity.Property(e => e.MaintenanceTypeId).HasColumnName("maintenance_type_id");
            entity.Property(e => e.PlannedDate).HasColumnName("planned_date");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValueSql("'запланировано'::character varying")
                .HasColumnName("status");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("updated_at");
            entity.Property(e => e.UpdatedBy).HasColumnName("updated_by");

            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.MaintenanceScheduleCreatedByNavigations)
                .HasForeignKey(d => d.CreatedBy)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("maintenance_schedule_created_by_fkey");

            entity.HasOne(d => d.Crew).WithMany(p => p.MaintenanceSchedules)
                .HasForeignKey(d => d.CrewId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("maintenance_schedule_crew_id_fkey");

            entity.HasOne(d => d.Equipment).WithMany(p => p.MaintenanceSchedules)
                .HasForeignKey(d => d.EquipmentId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("maintenance_schedule_equipment_id_fkey");

            entity.HasOne(d => d.MaintenanceType).WithMany(p => p.MaintenanceSchedules)
                .HasForeignKey(d => d.MaintenanceTypeId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("maintenance_schedule_maintenance_type_id_fkey");

            entity.HasOne(d => d.UpdatedByNavigation).WithMany(p => p.MaintenanceScheduleUpdatedByNavigations)
                .HasForeignKey(d => d.UpdatedBy)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("maintenance_schedule_updated_by_fkey");
        });

        modelBuilder.Entity<MaintenanceType>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("maintenance_types_pkey");

            entity.ToTable("maintenance_types");

            entity.HasIndex(e => e.Code, "maintenance_types_code_key").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Code)
                .HasMaxLength(20)
                .HasColumnName("code");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.DurationHours)
                .HasPrecision(5, 1)
                .HasColumnName("duration_hours");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasColumnName("is_active");
            entity.Property(e => e.Name)
                .HasMaxLength(150)
                .HasColumnName("name");
            entity.Property(e => e.PeriodDays).HasColumnName("period_days");
            entity.Property(e => e.PeriodHours).HasColumnName("period_hours");
            entity.Property(e => e.RequiresStop)
                .HasDefaultValue(true)
                .HasColumnName("requires_stop");
        });

        modelBuilder.Entity<Manufacturer>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("manufacturers_pkey");

            entity.ToTable("manufacturers");

            entity.HasIndex(e => e.Name, "manufacturers_name_key").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
        });

        modelBuilder.Entity<Material>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("materials_pkey");

            entity.ToTable("materials");

            entity.HasIndex(e => e.SupplierId, "ix_materials_supplier");

            entity.HasIndex(e => e.Code, "materials_code_key").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Code)
                .HasMaxLength(50)
                .HasColumnName("code");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasColumnName("is_active");
            entity.Property(e => e.MinStock)
                .HasPrecision(12, 3)
                .HasColumnName("min_stock");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
            entity.Property(e => e.StockQty)
                .HasPrecision(12, 3)
                .HasColumnName("stock_qty");
            entity.Property(e => e.StorageLocation)
                .HasMaxLength(100)
                .HasColumnName("storage_location");
            entity.Property(e => e.SupplierId).HasColumnName("supplier_id");
            entity.Property(e => e.Unit)
                .HasMaxLength(10)
                .HasColumnName("unit");
            entity.Property(e => e.UnitPrice)
                .HasPrecision(12, 2)
                .HasColumnName("unit_price");

            entity.HasOne(d => d.Supplier).WithMany(p => p.Materials)
                .HasForeignKey(d => d.SupplierId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("materials_supplier_id_fkey");
        });

        modelBuilder.Entity<Supplier>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("suppliers_pkey");

            entity.ToTable("suppliers");

            entity.HasIndex(e => e.Name, "suppliers_name_key").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("users_pkey");

            entity.ToTable("users");

            entity.HasIndex(e => e.CrewId, "ix_users_crew");

            entity.HasIndex(e => e.WorkshopId, "ix_users_workshop");

            entity.HasIndex(e => e.Email, "users_email_key").IsUnique();

            entity.HasIndex(e => e.Phone, "users_phone_key").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CrewId).HasColumnName("crew_id");
            entity.Property(e => e.Email)
                .HasMaxLength(150)
                .HasColumnName("email");
            entity.Property(e => e.FirstName)
                .HasMaxLength(100)
                .HasColumnName("first_name");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasColumnName("is_active");
            entity.Property(e => e.LastName)
                .HasMaxLength(100)
                .HasColumnName("last_name");
            entity.Property(e => e.MiddleName)
                .HasMaxLength(100)
                .HasColumnName("middle_name");
            entity.Property(e => e.PasswordHash)
                .HasMaxLength(255)
                .HasColumnName("password_hash");
            entity.Property(e => e.Phone)
                .HasMaxLength(20)
                .HasColumnName("phone");
            entity.Property(e => e.RegisteredAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("registered_at");
            entity.Property(e => e.Role)
                .HasMaxLength(30)
                .HasColumnName("role");
            entity.Property(e => e.WorkshopId).HasColumnName("workshop_id");

            entity.HasOne(d => d.Crew).WithMany(p => p.Users)
                .HasForeignKey(d => d.CrewId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("users_crew_id_fkey");

            entity.HasOne(d => d.Workshop).WithMany(p => p.Users)
                .HasForeignKey(d => d.WorkshopId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("users_workshop_id_fkey");
        });

        modelBuilder.Entity<WorkOrder>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("work_orders_pkey");

            entity.ToTable("work_orders");

            entity.HasIndex(e => e.CrewId, "ix_wo_crew");

            entity.HasIndex(e => e.EquipmentId, "ix_wo_equipment");

            entity.HasIndex(e => e.Status, "ix_wo_status");

            entity.HasIndex(e => e.ScheduleId, "ux_wo_one_per_schedule")
                .IsUnique()
                .HasFilter("(schedule_id IS NOT NULL)");

            entity.HasIndex(e => e.Number, "work_orders_number_key").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.ActualEnd).HasColumnName("actual_end");
            entity.Property(e => e.ActualStart).HasColumnName("actual_start");
            entity.Property(e => e.CompletionReport).HasColumnName("completion_report");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("created_at");
            entity.Property(e => e.CreatedBy).HasColumnName("created_by");
            entity.Property(e => e.CrewId).HasColumnName("crew_id");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.DowntimeHours)
                .HasPrecision(8, 2)
                .HasColumnName("downtime_hours");
            entity.Property(e => e.EquipmentId).HasColumnName("equipment_id");
            entity.Property(e => e.FailureReason).HasColumnName("failure_reason");
            entity.Property(e => e.MaintenanceTypeId).HasColumnName("maintenance_type_id");
            entity.Property(e => e.MasterId).HasColumnName("master_id");
            entity.Property(e => e.Number)
                .HasMaxLength(20)
                .HasDefaultValueSql("((('Z-'::text || (EXTRACT(year FROM now()))::integer) || '-'::text) || lpad((nextval('work_order_seq'::regclass))::text, 4, '0'::text))")
                .HasColumnName("number");
            entity.Property(e => e.PlannedEnd).HasColumnName("planned_end");
            entity.Property(e => e.PlannedStart).HasColumnName("planned_start");
            entity.Property(e => e.Priority)
                .HasMaxLength(20)
                .HasColumnName("priority");
            entity.Property(e => e.ScheduleId).HasColumnName("schedule_id");
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .HasDefaultValueSql("'создана'::character varying")
                .HasColumnName("status");
            entity.Property(e => e.Type)
                .HasMaxLength(20)
                .HasColumnName("type");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("updated_at");
            entity.Property(e => e.UpdatedBy).HasColumnName("updated_by");

            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.WorkOrderCreatedByNavigations)
                .HasForeignKey(d => d.CreatedBy)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("work_orders_created_by_fkey");

            entity.HasOne(d => d.Crew).WithMany(p => p.WorkOrders)
                .HasForeignKey(d => d.CrewId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("work_orders_crew_id_fkey");

            entity.HasOne(d => d.Equipment).WithMany(p => p.WorkOrders)
                .HasForeignKey(d => d.EquipmentId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("work_orders_equipment_id_fkey");

            entity.HasOne(d => d.MaintenanceType).WithMany(p => p.WorkOrders)
                .HasForeignKey(d => d.MaintenanceTypeId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("work_orders_maintenance_type_id_fkey");

            entity.HasOne(d => d.Master).WithMany(p => p.WorkOrderMasters)
                .HasForeignKey(d => d.MasterId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("work_orders_master_id_fkey");

            entity.HasOne(d => d.Schedule).WithOne(p => p.WorkOrder)
                .HasForeignKey<WorkOrder>(d => d.ScheduleId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("work_orders_schedule_id_fkey");

            entity.HasOne(d => d.UpdatedByNavigation).WithMany(p => p.WorkOrderUpdatedByNavigations)
                .HasForeignKey(d => d.UpdatedBy)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("work_orders_updated_by_fkey");
        });

        modelBuilder.Entity<WorkOrderMaterial>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("work_order_materials_pkey");

            entity.ToTable("work_order_materials");

            entity.HasIndex(e => e.MaterialId, "ix_wom_material");

            entity.HasIndex(e => e.WorkOrderId, "ix_wom_order");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.MaterialId).HasColumnName("material_id");
            entity.Property(e => e.Quantity)
                .HasPrecision(12, 3)
                .HasColumnName("quantity");
            entity.Property(e => e.UnitPrice)
                .HasPrecision(12, 2)
                .HasColumnName("unit_price");
            entity.Property(e => e.WorkOrderId).HasColumnName("work_order_id");
            entity.Property(e => e.WrittenOffAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("written_off_at");
            entity.Property(e => e.WrittenOffBy).HasColumnName("written_off_by");

            entity.HasOne(d => d.Material).WithMany(p => p.WorkOrderMaterials)
                .HasForeignKey(d => d.MaterialId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("work_order_materials_material_id_fkey");

            entity.HasOne(d => d.WorkOrder).WithMany(p => p.WorkOrderMaterials)
                .HasForeignKey(d => d.WorkOrderId)
                .HasConstraintName("work_order_materials_work_order_id_fkey");

            entity.HasOne(d => d.WrittenOffByNavigation).WithMany(p => p.WorkOrderMaterials)
                .HasForeignKey(d => d.WrittenOffBy)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("work_order_materials_written_off_by_fkey");
        });

        modelBuilder.Entity<Workshop>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("workshops_pkey");

            entity.ToTable("workshops");

            entity.HasIndex(e => e.Code, "workshops_code_key").IsUnique();

            entity.HasIndex(e => e.Name, "workshops_name_key").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Code)
                .HasMaxLength(20)
                .HasColumnName("code");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
        });
        modelBuilder.HasSequence("work_order_seq");

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
