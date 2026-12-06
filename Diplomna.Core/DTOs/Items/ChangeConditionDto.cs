using System.ComponentModel.DataAnnotations;

using Diplomna.Data.Models.Enums;

namespace Diplomna.Core.DTOs.Items
{
    public class ChangeConditionDto
    {
        /// <summary>
        /// "New", "Good", "Bad", "Broken" or "Unusable".
        /// </summary>
        [Required]
        [EnumDataType(typeof(ItemCondition))]
        public ItemCondition? Condition { get; set; }
    }
}
