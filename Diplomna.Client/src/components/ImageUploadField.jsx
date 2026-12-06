import { useId, useRef, useState } from 'react';

import { ApiError } from '../api/client.js';
import { uploadsApi } from '../api/inventoryApi.js';
import ItemImage from './ItemImage.jsx';

const MAX_MB = 5;

/**
 * Picks an image and uploads it straight away. `value` is the uploaded image URL (or '').
 * `onUploadingChange(true/false)` lets the form wait for the upload before submitting.
 */
export default function ImageUploadField({ value, onChange, onUploadingChange, errors }) {
  const inputId = useId();
  const inputRef = useRef(null);
  const [isUploading, setIsUploading] = useState(false);
  const [uploadError, setUploadError] = useState(null);

  function setUploading(state) {
    setIsUploading(state);
    onUploadingChange?.(state);
  }

  async function handleFile(event) {
    const file = event.target.files?.[0];
    event.target.value = ''; // so choosing the same file again still fires onChange
    if (!file) {
      return;
    }

    setUploadError(null);
    if (file.size > MAX_MB * 1024 * 1024) {
      setUploadError(`The image must be ${MAX_MB} MB or smaller.`);
      return;
    }

    setUploading(true);
    try {
      const { url } = await uploadsApi.uploadImage(file);
      onChange(url);
    } catch (err) {
      setUploadError(
        err instanceof ApiError ? err.fieldErrors.file?.[0] ?? err.message : 'Could not upload the image.',
      );
    } finally {
      setUploading(false);
    }
  }

  const allErrors = [...(errors ?? []), ...(uploadError ? [uploadError] : [])];

  return (
    <div className="form-field">
      <label htmlFor={inputId}>Image (optional)</label>
      <div className="image-upload">
        <ItemImage src={value} name="?" className="image-upload-preview" />
        <div className="image-upload-actions">
          <input
            id={inputId}
            ref={inputRef}
            type="file"
            accept="image/jpeg,image/png,image/webp,image/gif"
            className="visually-hidden"
            onChange={handleFile}
          />
          <button
            type="button"
            className="btn btn-secondary btn-sm"
            onClick={() => inputRef.current?.click()}
            disabled={isUploading}
          >
            {isUploading ? 'Uploading...' : value ? 'Change image' : 'Choose image'}
          </button>
          {value && !isUploading && (
            <button type="button" className="btn btn-danger-ghost btn-sm" onClick={() => onChange('')}>
              Remove
            </button>
          )}
          <span className="field-hint">JPG, PNG, WebP or GIF, up to {MAX_MB} MB.</span>
        </div>
      </div>
      {allErrors.map((message) => (
        <span key={message} className="field-error">
          {message}
        </span>
      ))}
    </div>
  );
}
