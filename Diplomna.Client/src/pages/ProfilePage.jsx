import { Link } from 'react-router-dom';

import Alert from '../components/Alert.jsx';
import Avatar from '../components/Avatar.jsx';
import { RestrictionBadge, RoleBadge } from '../components/Badge.jsx';
import Loading from '../components/Loading.jsx';
import useProfile from '../hooks/useProfile.js';
import { formatDate } from '../utils/format.js';

export default function ProfilePage() {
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
        <div className="person person-lg">
          <Avatar name={profile.displayName} size="lg" />
          <div className="person-text">
            <h1>{profile.displayName}</h1>
            <span className="muted">@{profile.userName}</span>
          </div>
        </div>
        <Link to="/profile/edit" className="btn btn-primary">
          Edit account
        </Link>
      </div>

      <section className="card">
        <h2>Account details</h2>
        <dl className="details">
          <dt>Username</dt>
          <dd>{profile.userName}</dd>

          <dt>Email</dt>
          <dd>{profile.email}</dd>

          <dt>First name</dt>
          <dd>{profile.firstName || <span className="muted">Not set</span>}</dd>

          <dt>Last name</dt>
          <dd>{profile.lastName || <span className="muted">Not set</span>}</dd>
        </dl>
      </section>

      <section className="card">
        <h2>Labs</h2>
        {profile.labs.length === 0 ? (
          <p className="muted">You are not a member of any lab yet.</p>
        ) : (
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr>
                  <th>Name</th>
                  <th>Role</th>
                  <th>Type</th>
                  <th>Joined</th>
                </tr>
              </thead>
              <tbody>
                {profile.labs.map((lab) => (
                  <tr key={lab.id}>
                    <td>
                      <Link to={`/labs/${lab.id}`}>{lab.name}</Link>
                    </td>
                    <td>
                      <RoleBadge role={lab.role} />
                    </td>
                    <td>
                      <RestrictionBadge isRestricted={lab.isRestricted} />
                    </td>
                    <td className="muted nowrap">{formatDate(lab.joinedOn)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </div>
  );
}
