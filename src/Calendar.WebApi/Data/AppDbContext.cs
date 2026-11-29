using Calendar.WebApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace Calendar.WebApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<MeetingType> MeetingTypes => Set<MeetingType>();

    public DbSet<AvailabilityWindow> AvailabilityWindows => Set<AvailabilityWindow>();

    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        => configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MeetingType>(entity =>
        {
            entity.Property(meetingType => meetingType.Name).HasMaxLength(100);
            entity.Property(meetingType => meetingType.Description).HasMaxLength(500);
        });
        modelBuilder.Entity<Booking>(entity =>
        {
            entity.Property(booking => booking.GuestName).HasMaxLength(100);
            entity.HasOne(booking => booking.MeetingType)
                .WithMany()
                .HasForeignKey(booking => booking.MeetingTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
