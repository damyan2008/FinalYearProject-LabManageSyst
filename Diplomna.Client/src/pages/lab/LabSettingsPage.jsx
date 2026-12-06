import { useState } from 'react';
import { useNavigate } from 'react-router-dom';

import { ApiError } from '../../api/client.js';
import { labsApi } from '../../api/labsApi.js';
import Alert from '../../components/Alert.jsx';
import FormField from '../../components/FormField.jsx';
import Modal from '../../components/Modal.jsx';
import { useLab } from '../../hooks/useLab.js';

/** Leave the lab, and (owners only) delete it. */
export default function LabSettingsPage() {
  const { labId, lab } = useLab();
  const navigate = useNavigate();
  const [error, setError] = useState(null);
  const [isLeaving, setIsLeaving] = useState(false);
  const [showDelete, setShowDelete] = useState(false);

  async function handleLeave() {
    if (!window.confirm(`Leave ${lab.name}? You will need a new invitation to come back.`)) {
      return;
    }

    setError(null);
    setIsLeaving(true);
    try {
      await labsApi.leave(labId);
      navigate('/labs', { replace: true });
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not reach the server.');
      setIsLeaving(false);
    }
  }

  return (
    <>
      <Alert>{error}</Alert>

      <section className="card">
        <h2>Leave lab</h2>
        <p className="muted">You will lose access to this lab&apos;s items and to-buy list.</p>
        {!lab.canLeave && lab.leaveBlockedReason && <p className="notice">{lab.leaveBlockedReason}</p>}
        <button
          type="button"
          className="btn btn-secondary"
          onClick={handleLeave}
          disabled={!lab.canLeave || isLeaving}
        >
          {isLeaving ? 'Leaving...' : 'Leave lab'}
        </button>
      </section>

      {lab.canDeleteLab && (
        <section className="card danger-zone">
          <h2>Delete lab</h2>
          <p className="muted">
            The lab disappears for every member, together with its sectors, items and to-buy list.
            Pending invitations are cancelled.
          </p>
          <button type="button" className="btn btn-danger" onClick={() => setShowDelete(true)}>
            Delete lab
          </button>
        </section>
      )}

      {showDelete && (
        <DeleteLabDialog
          lab={lab}
          onClose={() => setShowDelete(false)}
          onDeleted={() => navigate('/labs', { replace: true })}
        />
      )}
    </>
  );
}

/** Asks for the lab's name before deleting, so it can't happen by accident. */
function DeleteLabDialog({ lab, onClose, onDeleted }) {
  const [confirmName, setConfirmName] = useState('');
  const [error, setError] = useState(null);
  const [isDeleting, setIsDeleting] = useState(false);
  const matches = confirmName.trim() === lab.name;

  async function handleSubmit(event) {
    event.preventDefault();
    if (!matches) {
      return;
    }

    setError(null);
    setIsDeleting(true);
    try {
      await labsApi.delete(lab.id);
      onDeleted();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not reach the server.');
      setIsDeleting(false);
    }
  }

  return (
    <Modal title="Delete lab" onClose={onClose} labelledBy="delete-lab-title">
      <form className="modal-form" onSubmit={handleSubmit} noValidate>
        <Alert>{error}</Alert>
        <p>
          This removes <strong>{lab.name}</strong> for all {lab.members.length} member
          {lab.members.length === 1 ? '' : 's'}.
        </p>
        <FormField
          label={`Type "${lab.name}" to confirm`}
          name="confirm-lab-name"
          value={confirmName}
          onChange={(event) => setConfirmName(event.target.value)}
          autoComplete="off"
          autoFocus
        />
        <div className="modal-actions">
          <button type="button" className="btn btn-secondary" onClick={onClose} disabled={isDeleting}>
            Cancel
          </button>
          <button type="submit" className="btn btn-danger" disabled={!matches || isDeleting}>
            {isDeleting ? 'Deleting...' : 'Delete lab'}
          </button>
        </div>
      </form>
    </Modal>
  );
}
