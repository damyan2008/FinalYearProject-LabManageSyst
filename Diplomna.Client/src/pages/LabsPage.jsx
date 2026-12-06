import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';

import { labsApi } from '../api/labsApi.js';
import Alert from '../components/Alert.jsx';
import { RestrictionBadge, RoleBadge } from '../components/Badge.jsx';
import Loading from '../components/Loading.jsx';

export default function LabsPage() {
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
        <h1>Labs</h1>
        <Link to="/labs/new" className="btn btn-primary">
          Create a lab
        </Link>
      </div>

      {!labs && !error && <Loading />}
      <Alert>{error}</Alert>

      {labs && labs.length === 0 && (
        <div className="card empty-state">
          <h2>No labs yet</h2>
          <p className="muted">Create your first lab, or wait for someone to invite you to theirs.</p>
          <Link to="/labs/new" className="btn btn-primary">
            Create a lab
          </Link>
        </div>
      )}

      {labs && labs.length > 0 && (
        <div className="lab-grid">
          {labs.map((lab) => (
            <Link key={lab.id} to={`/labs/${lab.id}`} className="card lab-card">
              <div className="lab-card-head">
                <h2>{lab.name}</h2>
                <RoleBadge role={lab.myRole} />
              </div>
              <p className="muted lab-card-description">{lab.description || 'No description.'}</p>
              <div className="lab-card-foot">
                <span className="muted">
                  {lab.memberCount} {lab.memberCount === 1 ? 'member' : 'members'}
                </span>
                <RestrictionBadge isRestricted={lab.isRestricted} />
              </div>
            </Link>
          ))}
        </div>
      )}
    </div>
  );
}
