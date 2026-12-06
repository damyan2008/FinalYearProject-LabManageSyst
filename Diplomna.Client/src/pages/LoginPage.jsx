import { Link, useLocation, useNavigate } from 'react-router-dom';

import Alert from '../components/Alert.jsx';
import AuthShell from '../components/AuthShell.jsx';
import FormField from '../components/FormField.jsx';
import { useAuth } from '../context/AuthContext.jsx';
import useForm from '../hooks/useForm.js';

export default function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const { values, handleChange, submit, errors, message, isSubmitting } = useForm({
    login: '',
    password: '',
    rememberMe: false,
  });

  const handleSubmit = submit(async ({ login: loginName, password, rememberMe }) => {
    await login(loginName, password, rememberMe);
    navigate(location.state?.from?.pathname ?? '/home', { replace: true });
  });

  return (
    <AuthShell>
      <form className="card auth-card" onSubmit={handleSubmit} noValidate>
        <h1>Log in</h1>

        <Alert messages={errors['']}>{message}</Alert>

        <FormField
          label="Email or username"
          name="login"
          value={values.login}
          onChange={handleChange}
          errors={errors.login}
          autoComplete="username"
          autoFocus
          required
        />

        <FormField
          label="Password"
          name="password"
          type="password"
          value={values.password}
          onChange={handleChange}
          errors={errors.password}
          autoComplete="current-password"
          required
        />

        <label className="checkbox">
          <input
            type="checkbox"
            name="rememberMe"
            checked={values.rememberMe}
            onChange={handleChange}
          />
          Remember me
        </label>

        <button type="submit" className="btn btn-primary btn-block" disabled={isSubmitting}>
          {isSubmitting ? 'Logging in...' : 'Log in'}
        </button>

        <p className="auth-switch">
          No account yet? <Link to="/register">Register</Link>
        </p>
      </form>
    </AuthShell>
  );
}
