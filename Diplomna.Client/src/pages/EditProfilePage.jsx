import { useState } from 'react';
import { Link } from 'react-router-dom';

import { accountApi } from '../api/accountApi.js';
import Alert from '../components/Alert.jsx';
import FormField from '../components/FormField.jsx';
import Loading from '../components/Loading.jsx';
import { useAuth } from '../context/AuthContext.jsx';
import useForm from '../hooks/useForm.js';
import useProfile from '../hooks/useProfile.js';

export default function EditProfilePage() {
  const { profile, error, isLoading } = useProfile();

  if (isLoading) {
    return <Loading />;
  }

  if (error) {
    return (
      <div className="container">
        <Alert>{error}</Alert>
      </div>
    );
  }

  return (
    <div className="container container-narrow">
      <div className="page-header">
        <h1>Account settings</h1>
        <Link to="/profile" className="btn btn-secondary">
          Back to profile
        </Link>
      </div>

      <AccountDetailsForm profile={profile} />
      <ChangePasswordForm />
    </div>
  );
}

function AccountDetailsForm({ profile }) {
  const { setUser } = useAuth();
  const [success, setSuccess] = useState(null);
  const { values, handleChange, submit, errors, message, isSubmitting } = useForm({
    firstName: profile.firstName ?? '',
    lastName: profile.lastName ?? '',
    userName: profile.userName,
    email: profile.email,
  });

  const handleSubmit = submit(async (data) => {
    setSuccess(null);
    const updatedUser = await accountApi.updateProfile(data);
    setUser(updatedUser); // updates the name in the navbar
    setSuccess('Your account details were saved.');
  });

  return (
    <form className="card" onSubmit={handleSubmit} noValidate>
      <h2>Account details</h2>

      <Alert type="success">{success}</Alert>
      <Alert messages={errors['']}>{message}</Alert>

      <div className="form-row">
        <FormField
          label="First name"
          name="firstName"
          value={values.firstName}
          onChange={handleChange}
          errors={errors.firstName}
          autoComplete="given-name"
        />
        <FormField
          label="Last name"
          name="lastName"
          value={values.lastName}
          onChange={handleChange}
          errors={errors.lastName}
          autoComplete="family-name"
        />
      </div>

      <FormField
        label="Username"
        name="userName"
        value={values.userName}
        onChange={handleChange}
        errors={errors.userName}
        autoComplete="username"
        required
      />

      <FormField
        label="Email"
        name="email"
        type="email"
        value={values.email}
        onChange={handleChange}
        errors={errors.email}
        autoComplete="email"
        required
      />

      <button type="submit" className="btn btn-primary" disabled={isSubmitting}>
        {isSubmitting ? 'Saving...' : 'Save changes'}
      </button>
    </form>
  );
}

const emptyPasswords = { currentPassword: '', newPassword: '', confirmNewPassword: '' };

function ChangePasswordForm() {
  const [success, setSuccess] = useState(null);
  const { values, setValues, handleChange, submit, errors, message, isSubmitting } =
    useForm(emptyPasswords);

  const handleSubmit = submit(async (data) => {
    setSuccess(null);
    await accountApi.changePassword(data);
    setValues(emptyPasswords);
    setSuccess('Your password was changed.');
  });

  return (
    <form className="card" onSubmit={handleSubmit} noValidate>
      <h2>Change password</h2>

      <Alert type="success">{success}</Alert>
      <Alert messages={errors['']}>{message}</Alert>

      <FormField
        label="Current password"
        name="currentPassword"
        type="password"
        value={values.currentPassword}
        onChange={handleChange}
        errors={errors.currentPassword}
        autoComplete="current-password"
        required
      />

      <FormField
        label="New password"
        name="newPassword"
        type="password"
        value={values.newPassword}
        onChange={handleChange}
        errors={errors.newPassword}
        autoComplete="new-password"
        required
      />

      <FormField
        label="Confirm new password"
        name="confirmNewPassword"
        type="password"
        value={values.confirmNewPassword}
        onChange={handleChange}
        errors={errors.confirmNewPassword}
        autoComplete="new-password"
        required
      />

      <button type="submit" className="btn btn-primary" disabled={isSubmitting}>
        {isSubmitting ? 'Changing...' : 'Change password'}
      </button>
    </form>
  );
}
