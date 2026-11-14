using Diplomna.Data.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Diplomna.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : IdentityDbContext<ApplicationUser>(options)
    {
        public DbSet<Lab> Labs { get; set; } = null!;

        public DbSet<LabMember> LabMembers { get; set; } = null!;

        public DbSet<Item> Items { get; set; } = null!;

        public DbSet<ShoppingListItem> ShoppingListItems { get; set; } = null!;

        public DbSet<ItemLog> ItemLogs { get; set; } = null!;

        public DbSet<DeletionRequest> DeletionRequests { get; set; } = null!;

        public DbSet<Lesson> Lessons { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // LabMember: composite key, one membership per user per lab.
            builder.Entity<LabMember>(entity =>
            {
                entity.HasKey(lm => new { lm.LabId, lm.UserId });

                entity.HasOne(lm => lm.Lab)
                    .WithMany(l => l.Members)
                    .HasForeignKey(lm => lm.LabId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(lm => lm.User)
                    .WithMany(u => u.LabMemberships)
                    .HasForeignKey(lm => lm.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<Item>(entity =>
            {
                entity.HasOne(i => i.Lab)
                    .WithMany(l => l.Items)
                    .HasForeignKey(i => i.LabId)
                    .OnDelete(DeleteBehavior.Cascade);

                // Speeds up searching and "similar item" suggestions inside a lab.
                entity.HasIndex(i => new { i.LabId, i.Name });

                // Hide soft-deleted items from all normal queries.
                entity.HasQueryFilter(i => !i.IsDeleted);
            });

            // Only Lab -> X relationships cascade. Everything else is Restrict / NoAction -> SQL Server does not allow multiple cascade paths to the same table.
            builder.Entity<ShoppingListItem>(entity =>
            {
                entity.HasOne(s => s.Lab)
                    .WithMany(l => l.ShoppingListItems)
                    .HasForeignKey(s => s.LabId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(s => s.Item)
                    .WithMany()
                    .HasForeignKey(s => s.ItemId)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasOne(s => s.AddedBy)
                    .WithMany()
                    .HasForeignKey(s => s.AddedById)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<ItemLog>(entity =>
            {
                entity.HasOne(l => l.Lab)
                    .WithMany(lab => lab.ItemLogs)
                    .HasForeignKey(l => l.LabId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(l => l.Item)
                    .WithMany(i => i.Logs)
                    .HasForeignKey(l => l.ItemId)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasOne(l => l.User)
                    .WithMany(u => u.ItemLogs)
                    .HasForeignKey(l => l.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Used by the monthly cleanup.
                entity.HasIndex(l => l.Date);
            });

            builder.Entity<DeletionRequest>(entity =>
            {
                entity.HasOne(d => d.Item)
                    .WithMany(i => i.DeletionRequests)
                    .HasForeignKey(d => d.ItemId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(d => d.RequestedBy)
                    .WithMany()
                    .HasForeignKey(d => d.RequestedById)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(d => d.ReviewedBy)
                    .WithMany()
                    .HasForeignKey(d => d.ReviewedById)
                    .OnDelete(DeleteBehavior.Restrict);

                // Matches the Item query filter so filtered-out items don't break required navigations.
                entity.HasQueryFilter(d => !d.Item.IsDeleted);
            });

            builder.Entity<Lesson>(entity =>
            {
                entity.HasOne(l => l.Author)
                    .WithMany(u => u.Lessons)
                    .HasForeignKey(l => l.AuthorId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
