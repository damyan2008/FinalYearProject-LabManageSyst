import { Link } from 'react-router-dom';

import Badge from '../components/Badge.jsx';
import updates from '../content/updates.js';
import { useAuth } from '../context/AuthContext.jsx';
import { formatDate } from '../utils/format.js';

// What the project does, and how far along each part is.
const FEATURES = [
  {
    title: 'Labs and team roles',
    text: 'Create a lab, invite people by username and give them Owner, Admin or Member roles.',
    status: 'available',
  },
  {
    title: 'Inventory',
    text: 'Sort items into sectors, each with a photo, quantity, price and the condition of every piece.',
    status: 'available',
  },
  {
    title: 'To-buy list',
    text: 'Collect what the lab needs, see the total cost, buy with one click and revert a purchase if needed.',
    status: 'available',
  },
  {
    title: 'Activity log',
    text: 'Every addition and removal is recorded with the date and the person responsible.',
    status: 'development',
  },
  {
    title: 'Restricted labs',
    text: 'In restricted labs only admins can delete items or approve deletion requests from members.',
    // Done: only owners/admins can delete pieces. Still to do: deletion requests from members.
    status: 'development',
  },
  {
    title: 'Chat',
    text: 'Talk with the other members of a lab without leaving the app.',
    status: 'planned',
  },
  {
    title: 'Public lessons',
    text: 'Share know-how about lab equipment with everyone.',
    status: 'planned',
  },
];

const STATUS = {
  available: { tone: 'production', label: 'Available' },
  development: { tone: 'development', label: 'In development' },
  planned: { tone: 'planned', label: 'Planned' },
};

export default function AboutPage() {
  const { user } = useAuth();

  return (
    <div className="container">
      <section className="hero">
        <p className="eyebrow">Lab inventory management</p>
        <h1 className="hero-title">Lab Manager</h1>
        <p className="hero-text">
          A lightweight, free web application for managing the inventory of laboratories and companies. It
          reduces mistakes when tracking equipment, makes every change accountable, and speeds up how a team
          manages its resources.
        </p>

        {user ? (
          <div className="hero-actions">
            <Link to="/home" className="btn btn-primary">
              Go to your labs
            </Link>
          </div>
        ) : (
          <div className="hero-actions">
            <Link to="/register" className="btn btn-primary">
              Create an account
            </Link>
            <Link to="/login" className="btn btn-secondary">
              Log in
            </Link>
          </div>
        )}
      </section>

      <section className="section">
        <h2 className="section-title">What it does</h2>
        <div className="feature-grid">
          {FEATURES.map((feature) => (
            <article key={feature.title} className="card feature-card">
              <div className="feature-card-head">
                <h3>{feature.title}</h3>
                <Badge tone={STATUS[feature.status].tone}>{STATUS[feature.status].label}</Badge>
              </div>
              <p className="muted">{feature.text}</p>
            </article>
          ))}
        </div>
      </section>

      <section className="section" id="updates">
        <h2 className="section-title">Updates</h2>
        <div className="card updates">
          {updates.map((update) => (
            <article key={update.version} className="update">
              <div className="update-head">
                <Badge tone="primary">{update.version}</Badge>
                <h3>{update.title}</h3>
                {update.date && <time className="muted" dateTime={update.date}>{formatDate(update.date)}</time>}
              </div>
              <ul>
                {update.items.map((item) => (
                  <li key={item}>{item}</li>
                ))}
              </ul>
            </article>
          ))}
        </div>
      </section>
    </div>
  );
}
