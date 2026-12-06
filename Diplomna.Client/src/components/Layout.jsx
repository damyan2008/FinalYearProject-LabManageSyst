import { Link, NavLink, Outlet, useNavigate } from 'react-router-dom';

import { useAuth } from '../context/AuthContext.jsx';
import Avatar from './Avatar.jsx';
import NotificationBell from './NotificationBell.jsx';

/**
 * The same header on every page.
 * Logged out: About + "Log in" and "Register" buttons next to each other.
 * Logged in:  Home / Labs / About + notifications bell + profile + log out.
 */
export default function Layout() {
  const { user, isLoading, logout } = useAuth();
  const navigate = useNavigate();

  async function handleLogout() {
    await logout();
    navigate('/', { replace: true });
  }

  return (
    <div className="app">
      <header className="shell-header">
        <div className="shell-inner">
          <Link to={user ? '/home' : '/'} className="brand">
            <span className="brand-mark" aria-hidden="true">
              LM
            </span>
            Lab Manager
          </Link>

          <nav className="shell-nav" aria-label="Main">
            {user && (
              <>
                <NavLink to="/home">Home</NavLink>
                <NavLink to="/labs">Labs</NavLink>
              </>
            )}
            <NavLink to={user ? '/about' : '/'} end>
              About
            </NavLink>
          </nav>

          <div className="shell-actions">
            {!isLoading && !user && (
              <>
                <Link to="/login" className="btn btn-ghost-shell">
                  Log in
                </Link>
                <Link to="/register" className="btn btn-primary">
                  Register
                </Link>
              </>
            )}

            {user && (
              <>
                <NotificationBell />
                <NavLink to="/profile" className="shell-user" title="Your profile">
                  <Avatar name={user.displayName} size="sm" />
                  <span className="shell-user-name">{user.displayName}</span>
                </NavLink>
                <button type="button" className="btn btn-ghost-shell" onClick={handleLogout}>
                  Log out
                </button>
              </>
            )}
          </div>
        </div>
      </header>

      <main className="page">
        <Outlet />
      </main>
    </div>
  );
}
