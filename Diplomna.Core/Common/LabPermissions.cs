using Diplomna.Data.Models.Enums;

namespace Diplomna.Core.Common
{
    /// <summary>
    /// All rules about who may manage people inside a lab, in one place.
    ///
    /// Member        - can only view the lab.
    /// Administrator - can invite users, remove members/admins, and switch people between Member and Administrator.
    /// Owner         - can do everything: also make/remove owners and remove anyone.
    /// Nobody can change their own role or remove themselves this way (an owner can never step down).
    /// </summary>
    public static class LabPermissions
    {
        private static readonly LabRole[] OwnerAssignable = { LabRole.Member, LabRole.Administrator, LabRole.Owner };
        private static readonly LabRole[] AdminAssignable = { LabRole.Member, LabRole.Administrator };

        public static bool CanInvite(LabRole actorRole)
            => actorRole >= LabRole.Administrator;

        public static bool CanManageSectors(LabRole actorRole)
            => actorRole >= LabRole.Administrator;

        /// <summary>
        /// Deleting item pieces: anyone in an unrestricted lab, only owners and admins in a restricted one.
        /// </summary>
        public static bool CanDeleteItems(LabRole actorRole, bool isRestricted)
            => !isRestricted || actorRole >= LabRole.Administrator;

        /// <summary>
        /// Owners and admins add and remove autobuy settings directly and answer members' requests.
        /// Members can only ask (their requests need an owner's or admin's approval).
        /// </summary>
        public static bool CanManageAutoBuy(LabRole actorRole)
            => actorRole >= LabRole.Administrator;

        public static bool CanDeleteLab(LabRole actorRole)
            => actorRole == LabRole.Owner;

        /// <summary>
        /// Anyone can leave, except the last remaining owner.
        /// </summary>
        public static bool CanLeave(LabRole actorRole, int ownerCount)
            => actorRole != LabRole.Owner || ownerCount > 1;

        /// <summary>
        /// The roles the actor may give to the target (excluding the target's current role).
        /// </summary>
        public static IReadOnlyList<LabRole> AssignableRoles(LabRole actorRole, LabRole targetRole, bool isSelf)
        {
            if (isSelf)
            {
                return Array.Empty<LabRole>();
            }

            var allowed = actorRole switch
            {
                LabRole.Owner => OwnerAssignable,
                LabRole.Administrator when targetRole != LabRole.Owner => AdminAssignable,
                _ => Array.Empty<LabRole>()
            };

            return allowed.Where(role => role != targetRole).ToList();
        }

        public static bool CanChangeRole(LabRole actorRole, LabRole targetRole, LabRole newRole, bool isSelf)
            => AssignableRoles(actorRole, targetRole, isSelf).Contains(newRole);

        public static bool CanRemove(LabRole actorRole, LabRole targetRole, bool isSelf)
            => !isSelf
                && (actorRole == LabRole.Owner
                    || (actorRole == LabRole.Administrator && targetRole != LabRole.Owner));
    }
}
