import { useState } from 'react';

import { ApiError } from '../../api/client.js';
import { itemsApi, toBuyApi } from '../../api/inventoryApi.js';
import Alert from '../Alert.jsx';
import FormField from '../FormField.jsx';
import ImageUploadField from '../ImageUploadField.jsx';
import Modal from '../Modal.jsx';

const TARGET_ITEMS = 'items';
const TARGET_TO_BUY = 'toBuy';

/**
 * Add an item either straight into a sector, or onto the lab's to-buy list.
 * New items always start in "New" condition, so there is no condition field.
 */
export default function AddItemModal({ labId, sectors, defaultSectorId, onClose, onAdded }) {
  const [values, setValues] = useState({
    name: '',
    description: '',
    brand: '',
    sectorId: defaultSectorId ? String(defaultSectorId) : String(sectors[0]?.id ?? ''),
    quantity: '1',
    price: '',
    imageUrl: '',
  });
  const [errors, setErrors] = useState({});
  const [message, setMessage] = useState(null);
  const [isUploading, setIsUploading] = useState(false);
  const [submitting, setSubmitting] = useState(null); // which button is busy

  function set(field) {
    return (event) => setValues((current) => ({ ...current, [field]: event.target.value }));
  }

  function validate() {
    const found = {};
    if (!values.name.trim()) found.name = ['Enter a name.'];
    if (!values.sectorId) found.sectorId = ['Choose a sector.'];
    const quantity = Number(values.quantity);
    if (!Number.isInteger(quantity) || quantity < 1 || quantity > 500) {
      found.quantity = ['Quantity must be a whole number from 1 to 500.'];
    }
    if (values.price !== '' && (Number.isNaN(Number(values.price)) || Number(values.price) < 0)) {
      found.price = ['Enter a price of 0 or more.'];
    }
    return found;
  }

  async function submit(target) {
    setMessage(null);
    const found = validate();
    setErrors(found);
    if (Object.keys(found).length > 0) {
      return;
    }

    const data = {
      sectorId: Number(values.sectorId),
      name: values.name.trim(),
      description: values.description.trim() || null,
      brand: values.brand.trim() || null,
      quantity: Number(values.quantity),
      price: values.price === '' ? 0 : Number(values.price),
      imageUrl: values.imageUrl || null,
    };

    setSubmitting(target);
    try {
      if (target === TARGET_ITEMS) {
        const result = await itemsApi.add(labId, data);
        onAdded(target, result.merged
          ? `Added ${result.addedUnits} more to "${result.itemName}".`
          : `"${result.itemName}" was added.`);
      } else {
        const entry = await toBuyApi.add(labId, data);
        onAdded(target, `"${entry.name}" was added to the to-buy list.`);
      }
    } catch (err) {
      if (err instanceof ApiError) {
        setErrors(err.fieldErrors);
        setMessage(err.message);
      } else {
        setMessage('Could not reach the server.');
      }
      setSubmitting(null);
    }
  }

  const disabled = submitting !== null || isUploading;

  return (
    <Modal title="Add item" onClose={onClose} labelledBy="add-item-title" size="lg">
      <form
        className="modal-form"
        noValidate
        onSubmit={(event) => {
          event.preventDefault();
          submit(TARGET_ITEMS);
        }}
      >
        <Alert messages={errors['']}>{message}</Alert>

        <FormField label="Name" name="item-name" value={values.name} onChange={set('name')} errors={errors.name}
          maxLength={100} autoFocus required />

        <FormField label="Description (optional)" name="item-description" as="textarea" rows={2}
          value={values.description} onChange={set('description')} errors={errors.description} maxLength={500} />

        <FormField label="Brand (optional)" name="item-brand" value={values.brand} onChange={set('brand')}
          errors={errors.brand} maxLength={100} />

        <div className="form-field">
          <label htmlFor="item-sector">Sector</label>
          <select id="item-sector" className="select select-block" value={values.sectorId}
            onChange={set('sectorId')} aria-invalid={errors.sectorId ? true : undefined}>
            {sectors.map((sector) => (
              <option key={sector.id} value={String(sector.id)}>
                {sector.name}
              </option>
            ))}
          </select>
          {errors.sectorId?.map((m) => (
            <span key={m} className="field-error">{m}</span>
          ))}
        </div>

        <div className="form-row">
          <FormField label="Quantity" name="item-quantity" type="number" min={1} max={500} step={1}
            value={values.quantity} onChange={set('quantity')} errors={errors.quantity} />
          <FormField label="Price per piece" name="item-price" type="number" min={0} step="0.01"
            value={values.price} onChange={set('price')} errors={errors.price} placeholder="0.00" />
        </div>

        <ImageUploadField
          value={values.imageUrl}
          onChange={(url) => setValues((current) => ({ ...current, imageUrl: url }))}
          onUploadingChange={setIsUploading}
          errors={errors.imageUrl}
        />

        <p className="field-hint">
          New items start in <strong>New</strong> condition. If the sector already has an item with this name,
          the pieces are added to it.
        </p>

        <div className="modal-actions">
          <button type="button" className="btn btn-secondary" disabled={disabled}
            onClick={() => submit(TARGET_TO_BUY)}>
            {submitting === TARGET_TO_BUY ? 'Adding...' : 'Add to to-buy list'}
          </button>
          <button type="submit" className="btn btn-primary" disabled={disabled}>
            {submitting === TARGET_ITEMS ? 'Adding...' : 'Add to sector'}
          </button>
        </div>
      </form>
    </Modal>
  );
}

