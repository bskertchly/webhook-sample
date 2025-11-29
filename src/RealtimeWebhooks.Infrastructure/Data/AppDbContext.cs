using Microsoft.EntityFrameworkCore;
using RealtimeWebhooks.Domain.Entities;

namespace RealtimeWebhooks.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<WebhookEvent> WebhookEvents => Set<WebhookEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Booking>(entity =>
        {
            entity.HasKey(b => b.Id);
            entity.Property(b => b.CustomerEmail)
                .IsRequired()
                .HasMaxLength(254);
            entity.Property(b => b.Status)
                .IsRequired()
                .HasMaxLength(50);
            entity.HasIndex(b => b.CustomerEmail);
            entity.HasIndex(b => b.Status);
        });

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Email)
                .IsRequired()
                .HasMaxLength(254);
            entity.Property(c => c.Name)
                .IsRequired()
                .HasMaxLength(200);
            entity.Property(c => c.Phone)
                .HasMaxLength(50);
            entity.HasIndex(c => c.Email)
                .IsUnique();
        });

        modelBuilder.Entity<WebhookEvent>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.AggregateType)
                .IsRequired()
                .HasMaxLength(100);
            entity.Property(e => e.EventType)
                .IsRequired()
                .HasMaxLength(100);
            entity.Property(e => e.PayloadJson)
                .IsRequired();
            entity.HasIndex(e => e.ProcessedAt);
            entity.HasIndex(e => e.FailedAt);
            entity.HasIndex(e => e.NextAttemptAfter);
            entity.HasIndex(e => new { e.AggregateType, e.AggregateId });
        });
    }
}