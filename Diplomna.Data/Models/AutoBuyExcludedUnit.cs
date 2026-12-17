namespace Diplomna.Data.Models
{
    /// <summary>
    /// A piece that was unticked in an autobuy setting: it is never replaced by that setting.
    /// </summary>
    public class AutoBuyExcludedUnit
    {
        public int AutoBuySettingItemId { get; set; }

        public AutoBuySettingItem AutoBuySettingItem { get; set; } = null!;

        public int ItemUnitId { get; set; }

        public ItemUnit ItemUnit { get; set; } = null!;
    }
}
