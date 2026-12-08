using Microsoft.EntityFrameworkCore;
using TindaTracker.Models;

namespace TindaTracker.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    public DbSet<User> Users { get; set; }
    public DbSet<ActivityLog> ActivityLogs { get; set; }
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<RestockingTrip> RestockingTrips => Set<RestockingTrip>();
    public DbSet<TripProduct> TripProducts => Set<TripProduct>();
    public DbSet<Delivery> Deliveries => Set<Delivery>();
    public DbSet<DeliveryProduct> DeliveryProducts => Set<DeliveryProduct>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<SpoilageRecord> SpoilageRecords => Set<SpoilageRecord>();
    public DbSet<SignUpRequest> SignUpRequests => Set<SignUpRequest>();

    // Soft delete: every query on these tables automatically skips rows where IsDeleted = true,
    // so the controllers do not have to check it each time.
    // Filter queries to show only Active records
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Supplier>().HasQueryFilter(x => x.Status == RecordStatus.Active);
        modelBuilder.Entity<Product>().HasQueryFilter(x => x.Status == RecordStatus.Active);
        modelBuilder.Entity<RestockingTrip>().HasQueryFilter(x => x.Status == RecordStatus.Active);
        modelBuilder.Entity<TripProduct>().HasQueryFilter(x => x.Status == RecordStatus.Active);
        modelBuilder.Entity<Delivery>().HasQueryFilter(x => x.Status == RecordStatus.Active);
        modelBuilder.Entity<DeliveryProduct>().HasQueryFilter(x => x.Status == RecordStatus.Active);
        modelBuilder.Entity<Payment>().HasQueryFilter(x => x.Status == RecordStatus.Active);
        modelBuilder.Entity<SpoilageRecord>().HasQueryFilter(x => x.Status == RecordStatus.Active);
    }
}