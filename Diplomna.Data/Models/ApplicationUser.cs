using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Data.Models
{
    public class ApplicationUser : IdentityUser
    {
        [MaxLength(UserFirstNameMaxLength)]
        public string? FirstName { get; set; }

        [MaxLength(UserLastNameMaxLength)]
        public string? LastName { get; set; }

        public ICollection<LabMember> LabMemberships { get; set; } = new HashSet<LabMember>();

        public ICollection<ItemLog> ItemLogs { get; set; } = new HashSet<ItemLog>();

        public ICollection<Lesson> Lessons { get; set; } = new HashSet<Lesson>();
    }
}
