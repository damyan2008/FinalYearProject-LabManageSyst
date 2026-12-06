import { useState } from 'react';

import { ApiError } from '../api/client.js';

/**
 * Keeps form values plus the error state coming back from the API.
 *
 * const { values, handleChange, submit, errors, message, isSubmitting } = useForm({ email: '' });
 * <form onSubmit={submit(async (values) => api.save(values))}>
 */
export default function useForm(initialValues) {
  const [values, setValues] = useState(initialValues);
  const [errors, setErrors] = useState({});
  const [message, setMessage] = useState(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  function handleChange(event) {
    const { name, type, value, checked } = event.target;
    setValues((current) => ({ ...current, [name]: type === 'checkbox' ? checked : value }));
  }

  function submit(action) {
    return async (event) => {
      event.preventDefault();
      setErrors({});
      setMessage(null);
      setIsSubmitting(true);

      try {
        await action(values);
      } catch (error) {
        if (error instanceof ApiError) {
          setErrors(error.fieldErrors);
          setMessage(error.message);
        } else {
          setMessage('Could not reach the server. Is the backend running?');
        }
      } finally {
        setIsSubmitting(false);
      }
    };
  }

  return { values, setValues, handleChange, submit, errors, message, isSubmitting };
}
