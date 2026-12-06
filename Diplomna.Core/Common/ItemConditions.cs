using Diplomna.Data.Models.Enums;

namespace Diplomna.Core.Common
{
    public static class ItemConditions
    {
        /// <summary>
        /// Broken and Unusable units stay in the list but don't count towards the quantity.
        /// </summary>
        public static bool IsUsable(ItemCondition condition)
            => condition < ItemCondition.Broken;
    }
}
