using Microsoft.EntityFrameworkCore;
using AtlasLinkAPI.Models;

namespace AtlasLinkAPI.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<TripPost> TripPosts => Set<TripPost>();
        public DbSet<TripImage> TripImages => Set<TripImage>();
        public DbSet<TripInterest> TripInterests => Set<TripInterest>();
        public DbSet<VisitedPlace> VisitedPlaces => Set<VisitedPlace>();
        public DbSet<Comment> Comments => Set<Comment>();
        public DbSet<UserMessage> Messages => Set<UserMessage>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>().HasKey(u => u.UserID);
            modelBuilder.Entity<TripPost>().HasKey(t => t.TripPostID);
            modelBuilder.Entity<TripImage>().HasKey(i => i.TripImageID);
            modelBuilder.Entity<VisitedPlace>().HasKey(v => v.VisitedPlaceID);
            modelBuilder.Entity<Comment>().HasKey(c => c.CommentID);
            modelBuilder.Entity<UserMessage>().HasKey(m => m.UserMessageID);

            // Enums as int
            modelBuilder.Entity<User>().Property(u => u.Role).HasConversion<int>();
            modelBuilder.Entity<TripPost>().Property(t => t.Status).HasConversion<int>();
            modelBuilder.Entity<TripPost>().Property(t => t.ModerationStatus).HasConversion<int>();

            // Relationships
            modelBuilder.Entity<TripPost>()
                .HasOne(t => t.Owner)
                .WithMany(u => u.TripPosts)
                .HasForeignKey(t => t.OwnerUserID)
                // SQL Server doesn't allow multiple cascade paths (e.g. User -> TripPosts -> Comments
                // and User -> Comments). Restrict prevents cycles/multiple paths.
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TripImage>()
                .HasOne(i => i.TripPost)
                .WithMany(t => t.Images)
                .HasForeignKey(i => i.TripPostID)
                .OnDelete(DeleteBehavior.Cascade);

            // Many-to-many (User <-> TripPost) via join entity
            modelBuilder.Entity<TripInterest>()
                .HasKey(x => new { x.UserID, x.TripPostID });

            modelBuilder.Entity<TripInterest>()
                .HasOne(x => x.User)
                .WithMany(u => u.Interests)
                .HasForeignKey(x => x.UserID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TripInterest>()
                .HasOne(x => x.TripPost)
                .WithMany(t => t.InterestedUsers)
                .HasForeignKey(x => x.TripPostID)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<VisitedPlace>()
                .HasOne(v => v.TripPost)
                .WithMany(t => t.VisitedPlaces)
                .HasForeignKey(v => v.TripPostID)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Comment>()
                .HasOne(c => c.TripPost)
                .WithMany(t => t.Comments)
                .HasForeignKey(c => c.TripPostID)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Comment>()
                .HasOne(c => c.User)
                .WithMany(u => u.Comments)
                .HasForeignKey(c => c.UserID)
                // Keep cascade from TripPost -> Comments, but restrict User -> Comments
                // to avoid multiple cascade paths on SQL Server.
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<UserMessage>()
                .HasOne(m => m.FromUser)
                .WithMany(u => u.SentMessages)
                .HasForeignKey(m => m.FromUserID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<UserMessage>()
                .HasOne(m => m.ToUser)
                .WithMany(u => u.ReceivedMessages)
                .HasForeignKey(m => m.ToUserID)
                .OnDelete(DeleteBehavior.Restrict);

            // Basic indexes
            modelBuilder.Entity<User>().HasIndex(u => u.UserName).IsUnique();
            modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
        }
    }
}
