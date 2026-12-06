import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';

import { labsApi } from '../api/labsApi.js';
import Alert from '../components/Alert.jsx';
import { RoleBadge } from '../components/Badge.jsx';
import Loading from '../components/Loading.jsx';
import { useAuth } from '../context/AuthContext.jsx';
import { useNotifications } from '../context/NotificationsContext.jsx';

export default function HomePage() {
  const { user } = useAuth();
  const { unreadCount } = useNotifications();
  const [labs, setLabs] = useState(null);
  const [error, setError] = useState(null);

  useEffect(() => {
    labsApi
      .getMine()
      .then(setLabs)
      .catch((err) => setError(err.message ?? 'Could not load your labs.'));
  }, []);

  return (
    <div className="container">
      <div className="page-header">
        <div>
          <h1>Welcome, {user.displayName}</h1>
          <p className="muted">Here is what is going on in your labs.</p>
        </div>
        <Link to="/labs/new" className="btn btn-primary">
          Create a lab
        </Link>
      </div>

      {unreadCount > 0 && (
        <Link to="/notifications" className="notice">
          You have <strong>{unreadCount}</strong> unread {unreadCount === 1 ? 'notification' : 'notifications'}.
          <span className="notice-arrow">View &rarr;</span>
        </Link>
      )}

      <section className="card">
        <div className="card-head">
          <h2>Your labs</h2>
          <Link to="/labs">See all</Link>
        </div>

        {!labs && !error && <Loading />}
        <Alert>{error}</Alert>

        {labs && labs.length === 0 && (
          <p className="muted">
            You are not in any lab yet. <Link to="/labs/new">Create one</Link> or ask someone to invite you.
          </p>
        )}

        {labs && labs.length > 0 && (
          <ul className="row-list">
            {labs.slice(0, 5).map((lab) => (
              <li key={lab.id}>
                <Link to={`/labs/${lab.id}`} className="row-link">
                  <span className="row-title">{lab.name}</span>
                  <span className="row-meta">
                    {lab.memberCount} {lab.memberCount === 1 ? 'member' : 'members'}
                    <RoleBadge role={lab.myRole} />
                  </span>
                </Link>
              </li>
            ))}
          </ul>
        )}
      </section>
    </div>
  );
}
