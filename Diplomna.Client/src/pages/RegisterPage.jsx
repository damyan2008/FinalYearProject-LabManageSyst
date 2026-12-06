import { Link, useNavigate } from 'react-router-dom';

import Alert from '../components/Alert.jsx';
import AuthShell from '../components/AuthShell.jsx';
import FormField from '../components/FormField.jsx';
import { useAuth } from '../context/AuthContext.jsx';
import useForm from '../hooks/useForm.js';

export default function RegisterPage() {
  const { register } = useAuth();
  const navigate = useNavigate();
  const { values, handleChange, submit, errors, message, isSubmitting } = useForm({
    firstName: '',
    lastName: '',
    userName: '',
    email: '',
    password: '',
    confirmPassword: '',
  });

  const handleSubmit = submit(async (data) => {
    await register(data);
    navigate('/home', { replace: true });
  });

  return (
    <AuthShell>
      <form className="card auth-card" onSubmit={handleSubmit} noValidate>
        <h1>Create an account</h1>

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

        <FormField
          label="Password"
          name="password"
          type="password"
          value={values.password}
          onChange={handleChange}
          errors={errors.password}
          autoComplete="new-password"
          required
        />

        <FormField
          label="Confirm password"
          name="confirmPassword"
          type="password"
          value={values.confirmPassword}
          onChange={handleChange}
          errors={errors.confirmPassword}
          autoComplete="new-password"
          required
        />

        <p className="hint">
          At least 6 characters, with an uppercase letter, a lowercase letter, a digit and a symbol.
        </p>

        <button type="submit" className="btn btn-primary btn-block" disabled={isSubmitting}>
          {isSubmitting ? 'Creating account...' : 'Register'}
        </button>

        <p className="auth-switch">
          Already have an account? <Link to="/login">Log in</Link>
        </p>
      </form>
    </AuthShell>
  );
}
