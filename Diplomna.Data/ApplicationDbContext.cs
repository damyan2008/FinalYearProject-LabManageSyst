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

        public DbSet<LabInvitation> LabInvitations { get; set; } = null!;

        public DbSet<Notification> Notifications { get; set; } = null!;

        public DbSet<Sector> Sectors { get; set; } = null!;

        public DbSet<ItemUnit> ItemUnits { get; set; } = null!;

        public DbSet<Purchase> Purchases { get; set; } = null!;

        public DbSet<PurchaseLine> PurchaseLines { get; set; } = null!;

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

                // NoAction: Lab -> Sector -> Item would be a second cascade path.
                entity.HasOne(i => i.Sector)
                    .WithMany(s => s.Items)
                    .HasForeignKey(i => i.SectorId)
                    .OnDelete(DeleteBehavior.NoAction);

                // Speeds up searching and "similar item" suggestions inside a lab.
                entity.HasIndex(i => new { i.LabId, i.Name });

                // Listing a sector's items and finding an item by name to merge into.
                entity.HasIndex(i => new { i.SectorId, i.Name });

                // Hide soft-deleted items from all normal queries.
                entity.HasQueryFilter(i => !i.IsDeleted);
            });

            builder.Entity<Sector>(entity =>
            {
                entity.HasOne(s => s.Lab)
                    .WithMany(l => l.Sectors)
                    .HasForeignKey(s => s.LabId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<ItemUnit>(entity =>
            {
                entity.HasOne(u => u.Item)
                    .WithMany(i => i.Units)
                    .HasForeignKey(u => u.ItemId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(u => u.PurchaseLine)
                    .WithMany(pl => pl.Units)
                    .HasForeignKey(u => u.PurchaseLineId)
                    .OnDelete(DeleteBehavior.NoAction);

                // Matches the Item query filter so units of hidden items are hidden too.
                // Deleted pieces (and pieces of deleted items) are hidden everywhere.
                entity.HasQueryFilter(u => !u.IsDeleted && !u.Item.IsDeleted);
            });

            builder.Entity<Purchase>(entity =>
            {
                entity.HasOne(p => p.Lab)
                    .WithMany(l => l.Purchases)
                    .HasForeignKey(p => p.LabId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(p => p.BoughtBy)
                    .WithMany()
                    .HasForeignKey(p => p.BoughtById)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(p => p.RevertedBy)
                    .WithMany()
                    .HasForeignKey(p => p.RevertedById)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<PurchaseLine>(entity =>
            {
                entity.HasOne(pl => pl.Purchase)
                    .WithMany(p => p.Lines)
                    .HasForeignKey(pl => pl.PurchaseId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(pl => pl.ShoppingListItem)
                    .WithMany()
                    .HasForeignKey(pl => pl.ShoppingListItemId)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasOne(pl => pl.Item)
                    .WithMany()
                    .HasForeignKey(pl => pl.ItemId)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            // Only Lab -> X relationships cascade. Everything else is Restrict / NoAction -> SQL Server does not allow multiple cascade paths to the same table.
            builder.Entity<ShoppingListItem>(entity =>
            {
                entity.HasOne(s => s.Lab)
                    .WithMany(l => l.ShoppingListItems)
                    .HasForeignKey(s => s.LabId)
                    .OnDelete(DeleteBehavior.Cascade);

                // NoAction: Lab -> Sector -> ShoppingListItem would be a second cascade path.
                entity.HasOne(s => s.Sector)
                    .WithMany(sec => sec.ShoppingListItems)
                    .HasForeignKey(s => s.SectorId)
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

            builder.Entity<LabInvitation>(entity =>
            {
                entity.HasOne(i => i.Lab)
                    .WithMany(l => l.Invitations)
                    .HasForeignKey(i => i.LabId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(i => i.InvitedUser)
                    .WithMany()
                    .HasForeignKey(i => i.InvitedUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(i => i.InvitedBy)
                    .WithMany()
                    .HasForeignKey(i => i.InvitedById)
                    .OnDelete(DeleteBehavior.Restrict);

                // Used to check for an existing pending invitation.
                entity.HasIndex(i => new { i.LabId, i.InvitedUserId, i.Status });
            });

            builder.Entity<Notification>(entity =>
            {
                entity.HasOne(n => n.User)
                    .WithMany()
                    .HasForeignKey(n => n.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                // NoAction: Lab -> Invitation -> Notification would be a second cascade path.
                entity.HasOne(n => n.LabInvitation)
                    .WithMany()
                    .HasForeignKey(n => n.LabInvitationId)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasOne(n => n.Purchase)
                    .WithMany()
                    .HasForeignKey(n => n.PurchaseId)
                    .OnDelete(DeleteBehavior.NoAction);

                // Listing a user's notifications, newest first.
                entity.HasIndex(n => new { n.UserId, n.CreatedOn });
            });
        }
    }
}
