namespace Diplomna.Core.DTOs.Account
{
    public class ProfileDto : UserDto
    {
        public List<LabSummaryDto> Labs { get; set; } = new List<LabSummaryDto>();
    }
}
