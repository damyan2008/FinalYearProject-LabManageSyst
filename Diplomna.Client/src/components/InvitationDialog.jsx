import { useState } from 'react';

import { ApiError } from '../api/client.js';
import { invitationsApi } from '../api/notificationsApi.js';
import { timeAgo } from '../utils/format.js';
import Alert from './Alert.jsx';
import Avatar from './Avatar.jsx';
import { RestrictionBadge } from './Badge.jsx';
import Modal from './Modal.jsx';

const STATUS_TEXT = {
  Accepted: 'You accepted this invitation.',
  Declined: 'You declined this invitation.',
  Cancelled: 'This invitation was cancelled.',
};

/**
 * "X invited you to join Y" with Accept / Decline, like accepting a repository invitation on GitHub.
 * onAccepted(labId) and onDeclined() are called after the API call succeeds.
 */
export default function InvitationDialog({ invitation, onClose, onAccepted, onDeclined }) {
  const [busy, setBusy] = useState(null); // 'accept' | 'decline' | null
  const [error, setError] = useState(null);
  const isPending = invitation.status === 'Pending';

  async function answer(action) {
    setBusy(action);
    setError(null);

    try {
      if (action === 'accept') {
        const { labId } = await invitationsApi.accept(invitation.id);
        onAccepted(labId);
      } else {
        await invitationsApi.decline(invitation.id);
        onDeclined();
      }
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not reach the server.');
      setBusy(null);
    }
  }

  return (
    <Modal onClose={onClose} labelledBy="invitation-title">
      <div className="invitation">
        <Avatar name={invitation.invitedByDisplayName} size="lg" />

        <h2 id="invitation-title" className="invitation-title">
          <strong>{invitation.invitedByUserName}</strong> invited you to join{' '}
          <strong>{invitation.labName}</strong>
        </h2>

        <p className="muted invitation-meta">
          Invited {timeAgo(invitation.createdOn)} &middot; {invitation.labMemberCount}{' '}
          {invitation.labMemberCount === 1 ? 'member' : 'members'} &middot;{' '}
          <RestrictionBadge isRestricted={invitation.labIsRestricted} />
        </p>

        {invitation.labDescription && <p className="invitation-description">{invitation.labDescription}</p>}

        <Alert>{error}</Alert>

        {isPending ? (
          <>
            <p className="muted invitation-note">You will join as a regular member.</p>
            <div className="invitation-actions">
              <button
                type="button"
                className="btn btn-primary"
                onClick={() => answer('accept')}
                disabled={busy !== null}
              >
                {busy === 'accept' ? 'Joining...' : 'Accept invitation'}
              </button>
              <button
                type="button"
                className="btn btn-secondary"
                onClick={() => answer('decline')}
                disabled={busy !== null}
              >
                {busy === 'decline' ? 'Declining...' : 'Decline'}
              </button>
            </div>
          </>
        ) : (
          <p className="muted">{STATUS_TEXT[invitation.status]}</p>
        )}
      </div>
    </Modal>
  );
}
