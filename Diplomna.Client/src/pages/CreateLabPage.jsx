import { Link, useNavigate } from 'react-router-dom';

import { labsApi } from '../api/labsApi.js';
import Alert from '../components/Alert.jsx';
import FormField from '../components/FormField.jsx';
import useForm from '../hooks/useForm.js';

export default function CreateLabPage() {
  const navigate = useNavigate();
  const { values, handleChange, submit, errors, message, isSubmitting } = useForm({
    name: '',
    description: '',
    isRestricted: false,
  });

  const handleSubmit = submit(async (data) => {
    const { id } = await labsApi.create(data);
    navigate(`/labs/${id}`);
  });

  return (
    <div className="container container-narrow">
      <div className="page-header">
        <h1>Create a lab</h1>
        <Link to="/labs" className="btn btn-secondary">
          Cancel
        </Link>
      </div>

      <form className="card" onSubmit={handleSubmit} noValidate>
        <Alert messages={errors['']}>{message}</Alert>

        <FormField
          label="Name"
          name="name"
          value={values.name}
          onChange={handleChange}
          errors={errors.name}
          maxLength={100}
          autoFocus
          required
        />

        <FormField
          label="Description"
          name="description"
          as="textarea"
          rows={4}
          value={values.description}
          onChange={handleChange}
          errors={errors.description}
          maxLength={1000}
          hint="Optional. What is this lab for?"
        />

        <label className="checkbox checkbox-card">
          <input type="checkbox" name="isRestricted" checked={values.isRestricted} onChange={handleChange} />
          <span>
            <strong>Restricted lab</strong>
            <span className="muted">
              Only owners and admins can delete items; members have to ask for approval. In an unrestricted
              lab every member can delete items.
            </span>
          </span>
        </label>

        <p className="field-hint">You will be the owner of the new lab.</p>

        <button type="submit" className="btn btn-primary" disabled={isSubmitting}>
          {isSubmitting ? 'Creating...' : 'Create lab'}
        </button>
      </form>
    </div>
  );
}
