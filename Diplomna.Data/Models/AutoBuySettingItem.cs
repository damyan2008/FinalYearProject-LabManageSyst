using System.ComponentModel.DataAnnotations;

namespace Diplomna.Data.Models
{
    /// <summary>
    /// An item covered by an autobuy setting. All of its pieces are covered (also ones added later),
    /// except the ones listed in <see cref="ExcludedUnits"/>.
    /// </summary>
    public class AutoBuySettingItem
    {
        [Key]
        public int Id { get; set; }

        public int AutoBuySettingId { get; set; }

        public AutoBuySetting AutoBuySetting { get; set; } = null!;

        public int ItemId { get; set; }

        public Item Item { get; set; } = null!;

        public ICollection<AutoBuyExcludedUnit> ExcludedUnits { get; set; } = new HashSet<AutoBuyExcludedUnit>();
    }
}
