using System.ComponentModel.DataAnnotations;

namespace Diplomna.Data.Models
{
    /// <summary>
    /// One click on "Buy" / "Buy selected": one or more to-buy entries moved into the sectors.
    /// Also one run of an autobuy setting: worn pieces replaced by new ones.
    /// Can be reverted as long as the bought units haven't been touched.
    /// </summary>
    public class Purchase
    {
        [Key]
        public int Id { get; set; }

        public DateTime BoughtOn { get; set; } = DateTime.UtcNow;

        public bool IsReverted { get; set; }

        public DateTime? RevertedOn { get; set; }

        public int LabId { get; set; }

        public Lab Lab { get; set; } = null!;

        public string BoughtById { get; set; } = null!;

        public ApplicationUser BoughtBy { get; set; } = null!;

        public string? RevertedById { get; set; }

        public ApplicationUser? RevertedBy { get; set; }

        /// <summary>
        /// Set when an autobuy setting made this purchase (it replaced worn pieces instead of buying to-buy entries).
        /// </summary>
        public int? AutoBuySettingId { get; set; }

        public AutoBuySetting? AutoBuySetting { get; set; }

        public ICollection<PurchaseLine> Lines { get; set; } = new HashSet<PurchaseLine>();
    }
}
