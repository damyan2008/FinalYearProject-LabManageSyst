namespace Diplomna.Data.Models.Enums
{
    /// <summary>
    /// Role of a user inside one lab. Higher value = more rights.
    /// </summary>
    public enum LabRole
    {
        Member = 0,
        Administrator = 1,
        Owner = 2
    }
}
