using ClientDashboard_API.Entities;
using ClientDashboard_API.Entities.ML.NET_Training_Entities;
using ClientDashboard_API.Helpers;
using Microsoft.EntityFrameworkCore;

namespace ClientDashboard_API.Data
{
    // <DataContext> mathces what EF Core DI system provides
    public class DataContext(DbContextOptions<DataContext> options) : DbContext(options)
    {
        public DbSet<UserBase> Users { get; set; }
        public DbSet<Client> Client { get; set; }

        public DbSet<Trainer> Trainer { get; set; }

        public DbSet<Workout> Workouts { get; set; }

        public DbSet<Payment> Payments { get; set; }

        public DbSet<Notification> Notification { get; set; }

        public DbSet<NotificationRecipientStatus> NotificationRecipientStatuses { get; set; }

        public DbSet<EmailVerificationToken> EmailVerificationToken { get; set; }

        public DbSet<PasswordResetToken> PasswordResetToken { get; set; }

        public DbSet<TrainerDailyRevenue> TrainerDailyRevenue { get; set; }

        public DbSet<ClientDailyFeature> ClientDailyFeature { get; set; }

        public DbSet<ClientChurnLabel> ClientChurnLabel { get; set; }

        public DbSet<BookingSeries> BookingSeries { get; set; }

        public DbSet<BookedSessionSlot> BookedSessionsSlot { get; set; }



        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // set filter to only query user types that are not soft deleted
            // unless explicitly using IgnoreQueryFilters()
            builder.Entity<UserBase>(entity =>
            {
                entity.HasQueryFilter(u => !u.IsDeleted);
            });

            builder.Entity<Client>(entity =>
            {
                entity.HasQueryFilter(c => !c.IsDeleted);
            });

            builder.Entity<Payment>(entity =>
            {
                entity.HasQueryFilter(p => p.IsVisible);
            });

            builder.Entity<UserBase>().ToTable("Users");
            builder.Entity<Client>().ToTable("Clients");
            builder.Entity<Workout>().ToTable("Workouts");
            builder.Entity<Trainer>().ToTable("Trainers");
            builder.Entity<Payment>().ToTable("Payments");
            builder.Entity<Notification>().ToTable("Notifications");
            builder.Entity<NotificationRecipientStatus>().ToTable("NotificationRecipientStatuses");
            builder.Entity<EmailVerificationToken>().ToTable("EmailVerificationTokens");
            builder.Entity<PasswordResetToken>().ToTable("PasswordResetTokens");
            builder.Entity<TrainerDailyRevenue>().ToTable("TrainerDailyRevenues");
            builder.Entity<ClientDailyFeature>().ToTable("ClientDailyFeatures");
            builder.Entity<ClientChurnLabel>().ToTable("ClientChurnLabels");
            builder.Entity<BookingSeries>().ToTable("BookingSeries");
            builder.Entity<BookedSessionSlot>().ToTable("BookedSessionsSlots");

            // explicit identity configuration
            builder.Entity<UserBase>()
                .Property(u => u.Id)
                .ValueGeneratedOnAdd()
                .UseIdentityColumn(1, 1);

            builder.Entity<UserBase>()
                .Property(u => u.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()")
                .ValueGeneratedOnAdd();

            builder.Entity<Client>()
                .Property(c => c.Id)
                .ValueGeneratedOnAdd()
                .UseIdentityColumn(1, 1);

            builder.Entity<Client>()
                .Property(c => c.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()")
                .ValueGeneratedOnAdd();

            builder.Entity<Trainer>()
                .Property(t => t.TimeZoneId)
                .HasDefaultValue(SupportedTimeZones.Default);

            builder.Entity<BookedSessionSlot>()
                .Property(s => s.StartDateTime)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

            builder.Entity<BookedSessionSlot>()
                .Property(s => s.EndDateTime)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

            builder.Entity<Workout>()
                .Property(w => w.StartDateTime)
                .HasConversion(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

            builder.Entity<Workout>()
                .Property(w => w.EndDateTime)
                .HasConversion(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);


            builder.Entity<Trainer>()
                .Property(t => t.AverageSessionPrice)
                .HasPrecision(18, 2);

            builder.Entity<Payment>()
                .Property(p => p.Amount)
                .HasPrecision(18, 2);

            builder.Entity<TrainerDailyRevenue>()
                .Property(m => m.AverageSessionPrice)
                .HasPrecision(18, 2);

            builder.Entity<TrainerDailyRevenue>()
                .Property(m => m.MonthlyRevenueThusFar)
                .HasPrecision(18, 2);

            builder.Entity<TrainerDailyRevenue>()
                .Property(m => m.RevenueToday)
                .HasPrecision(18, 2);

            builder.Entity<ClientDailyFeature>()
                .Property(c => c.LifeTimeValue)
                .HasPrecision(18, 2);

            // UserBase relationships

            builder.Entity<UserBase>()
                 .HasMany<NotificationRecipientStatus>()
                 .WithOne(n => n.User)
                 .HasForeignKey(n => n.UserId)
                 .OnDelete(DeleteBehavior.Cascade)
                 .IsRequired(true);

            // Client relationship
            builder.Entity<Client>()
                .HasMany(e => e.Workouts)
                .WithOne(e => e.Client) // reference in ClientWorkouts
                .HasForeignKey(e => e.ClientId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired(false);

            builder.Entity<Client>()
                .HasMany<ClientDailyFeature>()
                .WithOne(c => c.Client)
                .HasForeignKey(c => c.ClientId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired(true);

            builder.Entity<Client>()
                .HasMany<ClientChurnLabel>()
                .WithOne(c => c.Client)
                .HasForeignKey(c => c.ClientId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired(true);

            builder.Entity<Client>()
                .HasMany<BookingSeries>()
                .WithOne(b => b.Client)
                .HasForeignKey(b => b.ClientId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired(true);

            builder.Entity<Client>()
                .HasMany<BookedSessionSlot>()
                .WithOne(b => b.Client)
                .HasForeignKey(b => b.ClientId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired(true);

            // Trainer relationship
            builder.Entity<Trainer>()
                .HasMany(e => e.Clients)
                .WithOne(e => e.Trainer)
                .HasForeignKey(e => e.TrainerId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired(false);

            builder.Entity<Trainer>()
                .HasMany<TrainerDailyRevenue>()
                .WithOne(t => t.Trainer)
                .HasForeignKey(t => t.TrainerId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired(true);

            builder.Entity<Trainer>()
                .HasMany<BookingSeries>()
                .WithOne(b => b.Trainer)
                .HasForeignKey(b => b.TrainerId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired(true);

            builder.Entity<Trainer>()
                .HasMany<BookedSessionSlot>()
                .WithOne(b => b.Trainer)
                .HasForeignKey(b => b.TrainerId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired(true);

            // Nofitication relationships
            builder.Entity<Client>()
                .HasMany<Notification>()
                .WithOne(n => n.Client)
                .HasForeignKey(n => n.ClientId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            builder.Entity<Trainer>()
                .HasMany<Notification>()
                .WithOne(n => n.Trainer)
                .HasForeignKey(n => n.TrainerId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired(false);

            builder.Entity<Notification>()
                .HasMany(n => n.RecipientStatuses)
                .WithOne(n => n.Notification)
                .HasForeignKey(n => n.NotificationId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired(true);

            // Payment relationships
            builder.Entity<Client>()
                .HasMany<Payment>()
                .WithOne(p => p.Client)
                .HasForeignKey(p => p.ClientId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            builder.Entity<Trainer>()
                .HasMany<Payment>()
                .WithOne(p => p.Trainer)
                .HasForeignKey(p => p.TrainerId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired(true);

            // Booking Series relationships

            builder.Entity<BookingSeries>()
                .HasMany<BookedSessionSlot>()
                .WithOne(bs => bs.BookingSeries)
                .HasForeignKey(bs => bs.BookingSeriesId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            builder.Entity<Workout>()
                .HasOne(w => w.BookedSessionSlot)
                .WithMany()
                .HasForeignKey(w => w.BookedSessionSlotId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .IsRequired(false);

            // token specific relationships

            builder.Entity<EmailVerificationToken>()
                .HasOne(t => t.Trainer)
                .WithMany()
                .HasForeignKey(t => t.TrainerId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired(true);

            // Unique Constraints
            builder.Entity<NotificationRecipientStatus>()
                .HasIndex(x => new { x.NotificationId, x.UserId })
                .IsUnique();

            builder.Entity<TrainerDailyRevenue>()
                .HasIndex(x => new { x.TrainerId, x.AsOfDate })
                .IsUnique()
                .IsClustered(true);

            builder.Entity<TrainerDailyRevenue>()
                .HasKey(x => x.Id)
                .IsClustered(false);
        }
    }
}
