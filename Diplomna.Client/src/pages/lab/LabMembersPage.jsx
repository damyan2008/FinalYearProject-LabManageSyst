import { useState } from 'react';

import { ApiError } from '../../api/client.js';
import { labsApi } from '../../api/labsApi.js';
import Alert from '../../components/Alert.jsx';
import Avatar from '../../components/Avatar.jsx';
import { RoleBadge } from '../../components/Badge.jsx';
import UserSuggestInput from '../../components/UserSuggestInput.jsx';
import { useLab } from '../../hooks/useLab.js';
import { formatDate, timeAgo } from '../../utils/format.js';
import { roleLabel, sortRoles } from '../../utils/roles.js';

/** Members, their roles, inviting people and pending invitations. */
export default function LabMembersPage() {
  const { labId, lab, reloadLab: reload } = useLab();
  const [actionError, setActionError] = useState(null);
  /** Runs a member action, shows its error if it fails, then reloads the lab. */
  async function runAction(action) {
    setActionError(null);
    try {
      await action();
    } catch (err) {
      setActionError(err instanceof ApiError ? err.message : 'Could not reach the server.');
    }
    await reload();
  }

  function handleRoleChange(member, newRole) {
    if (newRole === 'Owner' && !window.confirm(`Make ${member.userName} an owner? Owners have full control of the lab.`)) {
      return;
    }
    runAction(() => labsApi.changeRole(labId, member.userId, newRole));
  }

  function handleRemove(member) {
    if (window.confirm(`Remove ${member.userName} from ${lab.name}?`)) {
      runAction(() => labsApi.removeMember(labId, member.userId));
    }
  }

  function handleCancelInvitation(invitation) {
    if (window.confirm(`Cancel the invitation for ${invitation.userName}?`)) {
      runAction(() => labsApi.cancelInvitation(labId, invitation.id));
    }
  }

  return (
    <>
      <Alert>{actionError}</Alert>

      {lab.canInvite && <InviteCard labId={labId} onInvited={reload} />}

      <section className="card">
        <div className="card-head">
          <h2>Members</h2>
          <span className="muted">{lab.members.length}</span>
        </div>

        <div className="table-wrap">
          <table className="table">
            <thead>
              <tr>
                <th>Member</th>
                <th>Role</th>
                <th>Joined</th>
                <th aria-label="Actions" />
              </tr>
            </thead>
            <tbody>
              {lab.members.map((member) => (
                <tr key={member.userId}>
                  <td>
                    <div className="person">
                      <Avatar name={member.displayName} size="sm" />
                      <div className="person-text">
                        <span className="person-name">
                          {member.displayName}
                          {member.isCurrentUser && <span className="muted"> (you)</span>}
                        </span>
                        <span className="muted">@{member.userName}</span>
                      </div>
                    </div>
                  </td>
                  <td>
                    {member.assignableRoles.length > 0 ? (
                      <select
                        className="select"
                        value={member.role}
                        onChange={(event) => handleRoleChange(member, event.target.value)}
                        aria-label={`Role of ${member.userName}`}
                      >
                        {sortRoles([member.role, ...member.assignableRoles]).map((role) => (
                          <option key={role} value={role}>
                            {roleLabel(role)}
                          </option>
                        ))}
                      </select>
                    ) : (
                      <RoleBadge role={member.role} />
                    )}
                  </td>
                  <td className="muted nowrap">{formatDate(member.joinedOn)}</td>
                  <td className="actions-cell">
                    {member.canRemove && (
                      <button type="button" className="btn btn-danger-ghost btn-sm" onClick={() => handleRemove(member)}>
                        Remove
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      {lab.canInvite && lab.pendingInvitations.length > 0 && (
        <section className="card">
          <div className="card-head">
            <h2>Pending invitations</h2>
            <span className="muted">{lab.pendingInvitations.length}</span>
          </div>
          <ul className="row-list">
            {lab.pendingInvitations.map((invitation) => (
              <li key={invitation.id} className="row">
                <div className="person">
                  <Avatar name={invitation.userName} size="sm" />
                  <div className="person-text">
                    <span className="person-name">@{invitation.userName}</span>
                    <span className="muted">
                      Invited by {invitation.invitedByUserName} &middot; {timeAgo(invitation.createdOn)}
                    </span>
                  </div>
                </div>
                <button
                  type="button"
                  className="btn btn-secondary btn-sm"
                  onClick={() => handleCancelInvitation(invitation)}
                >
                  Cancel
                </button>
              </li>
            ))}
          </ul>
        </section>
      )}
    </>
  );
}

function InviteCard({ labId, onInvited }) {
  const [userName, setUserName] = useState('');
  const [errors, setErrors] = useState({});
  const [message, setMessage] = useState(null);
  const [success, setSuccess] = useState(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  async function handleSubmit(event) {
    event.preventDefault();
    setErrors({});
    setMessage(null);
    setSuccess(null);

    if (!userName.trim()) {
      setErrors({ userName: ['Type the username of the person you want to invite.'] });
      return;
    }

    setIsSubmitting(true);
    try {
      const invitation = await labsApi.invite(labId, userName.trim());
      setSuccess(`Invitation sent to ${invitation.userName}.`);
      setUserName('');
      await onInvited();
    } catch (err) {
      if (err instanceof ApiError) {
        setErrors(err.fieldErrors);
        // Field errors are shown under the input; only show the general message otherwise.
        setMessage(err.fieldErrors.userName ? null : err.message);
      } else {
        setMessage('Could not reach the server.');
      }
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <section className="card">
      <h2>Invite someone</h2>
      <p className="muted">They will get a notification and join as a member once they accept.</p>

      <Alert type="success">{success}</Alert>
      <Alert messages={errors['']}>{message}</Alert>

      <form className="invite-form" onSubmit={handleSubmit} noValidate>
        <UserSuggestInput
          labId={labId}
          value={userName}
          onChange={setUserName}
          errors={errors.userName}
          disabled={isSubmitting}
        />
        <button type="submit" className="btn btn-primary" disabled={isSubmitting}>
          {isSubmitting ? 'Inviting...' : 'Invite'}
        </button>
      </form>
    </section>
  );
}
