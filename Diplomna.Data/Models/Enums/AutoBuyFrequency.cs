namespace Diplomna.Data.Models.Enums
{
    public enum AutoBuyFrequency
    {
        /// <summary>
        /// Once a week, on <see cref="AutoBuySetting.DayOfWeek"/>.
        /// </summary>
        Weekly = 0,

        /// <summary>
        /// Once a month, on <see cref="AutoBuySetting.DayOfMonth"/> (the last day in shorter months).
        /// </summary>
        Monthly = 1
    }
}
