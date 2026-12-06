import { useState } from 'react';

import { ApiError } from '../../api/client.js';
import { sectorsApi } from '../../api/inventoryApi.js';
import Alert from '../Alert.jsx';
import FormField from '../FormField.jsx';
import Modal from '../Modal.jsx';

/** Creates a sector (owners and admins only). */
export default function SectorFormModal({ labId, onClose, onCreated }) {
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [errors, setErrors] = useState({});
  const [message, setMessage] = useState(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  async function handleSubmit(event) {
    event.preventDefault();
    setMessage(null);

    if (!name.trim()) {
      setErrors({ name: ['Enter a name for the sector.'] });
      return;
    }

    setIsSubmitting(true);
    try {
      const sector = await sectorsApi.create(labId, { name: name.trim(), description: description.trim() || null });
      onCreated(sector);
    } catch (err) {
      if (err instanceof ApiError) {
        setErrors(err.fieldErrors);
        setMessage(err.fieldErrors.name ? null : err.message);
      } else {
        setMessage('Could not reach the server.');
      }
      setIsSubmitting(false);
    }
  }

  return (
    <Modal title="New sector" onClose={onClose} labelledBy="new-sector-title">
      <form className="modal-form" onSubmit={handleSubmit} noValidate>
        <p className="muted">Sectors group the lab's items, e.g. "Chemicals", "Glassware" or "Electronics".</p>
        <Alert messages={errors['']}>{message}</Alert>

        <FormField label="Name" name="sector-name" value={name} onChange={(e) => setName(e.target.value)}
          errors={errors.name} maxLength={100} autoFocus required />
        <FormField label="Description (optional)" name="sector-description" as="textarea" rows={2}
          value={description} onChange={(e) => setDescription(e.target.value)} errors={errors.description}
          maxLength={500} />

        <div className="modal-actions">
          <button type="button" className="btn btn-secondary" onClick={onClose} disabled={isSubmitting}>
            Cancel
          </button>
          <button type="submit" className="btn btn-primary" disabled={isSubmitting}>
            {isSubmitting ? 'Creating...' : 'Create sector'}
          </button>
        </div>
      </form>
    </Modal>
  );
}
