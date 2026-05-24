using BeautyJobSite.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BeautyJobSite.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public DbSet<ChatMessage> ChatMessages { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Service> Services { get; set; }
        public DbSet<MasterProfile> MasterProfiles { get; set; }
        public DbSet<MasterService> MasterServices { get; set; }
        public DbSet<Booking> Bookings { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<ShineBonus> ShineBonuses { get; set; }
        public DbSet<MasterWork> MasterWorks { get; set; }
        public DbSet<MasterCertificate> MasterCertificates { get; set; }
        public DbSet<MasterWorkLike> MasterWorkLikes { get; set; }
        public DbSet<WeeklyBattle> WeeklyBattles { get; set; }
        public DbSet<WeeklyBattleParticipant> WeeklyBattleParticipants { get; set; }
        public DbSet<BattleLike> BattleLikes { get; set; }
        public DbSet<BattleAchievement> BattleAchievements { get; set; }
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }


        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Booking>()
                .HasOne(b => b.Client)
                .WithMany(u => u.BookingsAsClient)
                .HasForeignKey(b => b.ClientId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Booking>()
                .HasOne(b => b.MasterProfile)
                .WithMany(mp => mp.BookingsAsMaster)
                .HasForeignKey(b => b.MasterProfileId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<MasterService>()
                .Property(ms => ms.Price)
                .HasColumnType("decimal(18,2)");

            builder.Entity<MasterWorkLike>()
                .HasIndex(l => new { l.UserId, l.MasterWorkId })
                .IsUnique();

            builder.Entity<BattleLike>()
                .HasIndex(l => new { l.UserId, l.ParticipantId })
                .IsUnique();

            builder.Entity<WeeklyBattleParticipant>()
                .HasIndex(p => new { p.WeeklyBattleId, p.MasterProfileId })
                .IsUnique();

            builder.Entity<MasterWorkLike>()
                .HasOne(l => l.User)
                .WithMany()
                .HasForeignKey(l => l.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<MasterWorkLike>()
                .HasOne(l => l.MasterWork)
                .WithMany(w => w.Likes)
                .HasForeignKey(l => l.MasterWorkId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<WeeklyBattleParticipant>()
                .HasOne(p => p.Battle)
                .WithMany(b => b.Participants)
                .HasForeignKey(p => p.WeeklyBattleId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<WeeklyBattleParticipant>()
                .HasOne(p => p.MasterProfile)
                .WithMany()
                .HasForeignKey(p => p.MasterProfileId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<WeeklyBattleParticipant>()
                .HasOne(p => p.Work)
                .WithMany()
                .HasForeignKey(p => p.MasterWorkId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<BattleLike>()
                .HasOne(l => l.User)
                .WithMany()
                .HasForeignKey(l => l.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<BattleLike>()
                .HasOne(l => l.Participant)
                .WithMany()
                .HasForeignKey(l => l.ParticipantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ChatMessage>()
        .HasOne(m => m.Sender)
        .WithMany()
        .HasForeignKey(m => m.SenderId)
        .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ChatMessage>()
                .HasOne(m => m.Receiver)
                .WithMany()
                .HasForeignKey(m => m.ReceiverId)
                .OnDelete(DeleteBehavior.Restrict);
        }

    }
}
