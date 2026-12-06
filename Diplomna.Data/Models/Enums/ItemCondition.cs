namespace Diplomna.Data.Models.Enums
{
    /// <summary>
    /// Condition of one physical unit of an item.
    /// Broken and Unusable units stay in the list but don't count towards the item's quantity.
    /// </summary>
    public enum ItemCondition
    {
        New = 0,
        Good = 1,
        Bad = 2,
        Broken = 3,
        Unusable = 4
    }
}
