import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';

import FeatureShowcase from '../components/about/FeatureShowcase.jsx';
import HeroDemo from '../components/about/HeroDemo.jsx';
import Icon from '../components/about/Icon.jsx';
import Reveal from '../components/about/Reveal.jsx';
import useInView from '../components/about/useInView.js';
import { useAuth } from '../context/AuthContext.jsx';
import '../components/about/about.css';

const STATS = [
  { value: 3, label: 'team roles', icon: 'users' },
  { value: 5, label: 'conditions per piece', icon: 'gauge' },
  { value: 8, label: 'spreadsheet formats', icon: 'file' },
  { value: 1, label: 'click to buy or revert', icon: 'cart' },
];

const STEPS = [
  { icon: 'flask', title: 'Create a lab', text: 'Restricted or open, for a class, a team or a whole company.' },
  { icon: 'users', title: 'Invite your team', text: 'Find people by username and give each one a role.' },
  { icon: 'layers', title: 'Split it into sectors', text: 'Electronics, chemistry, tools: whatever fits your space.' },
  { icon: 'cart', title: 'Track and restock', text: 'Plan purchases, buy them and watch the stock update.' },
];

export default function AboutPage() {
  const { user } = useAuth();

  return (
    <div className="about">
      <section className="about-hero">
        <div className="about-hero-bg" aria-hidden="true" />
        <div className="container about-hero-grid">
          <div className="about-hero-copy">
            <p className="about-pill">
              <span className="about-pill-dot" />
              Free lab inventory management
            </p>
            <h1 className="about-title">
              Know exactly <span className="about-title-accent">what&apos;s in your lab.</span>
            </h1>
            <p className="about-lead">
              Lab Manager keeps track of every piece of equipment, what condition it&apos;s in and what you still
              need to buy, so your whole team works from the same list.
            </p>
            <HeroActions user={user} />
            <ul className="about-hero-notes">
              <li>
                <Icon name="check" size={16} /> Runs in the browser
              </li>
              <li>
                <Icon name="check" size={16} /> No setup
              </li>
              <li>
                <Icon name="check" size={16} /> Free
              </li>
            </ul>
          </div>

          <div className="about-hero-visual">
            <p className="about-try" aria-hidden="true">
              Try it: tick a few items and buy them
              <svg width="38" height="30" viewBox="0 0 38 30" fill="none">
                <path d="M2 4c14 0 26 6 32 20" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" />
                <path d="M28 21l6 4 2-7" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" />
              </svg>
            </p>
            <HeroDemo />
          </div>
        </div>
      </section>

      <section className="container">
        <ul className="about-stats">
          {STATS.map((stat, i) => (
            <Reveal as="li" key={stat.label} delay={i * 80} className="about-stat">
              <span className="about-stat-icon">
                <Icon name={stat.icon} size={20} />
              </span>
              <CountUp to={stat.value} />
              <span className="about-stat-label">{stat.label}</span>
            </Reveal>
          ))}
        </ul>
      </section>

      <section className="container about-section">
        <Reveal className="about-section-head">
          <p className="eyebrow">Features</p>
          <h2 className="about-h2">Built around how labs actually work</h2>
          <p className="muted">Play with the examples below. They behave like the real thing.</p>
        </Reveal>
        <Reveal>
          <FeatureShowcase />
        </Reveal>
      </section>

      <section className="container about-section">
        <Reveal className="about-section-head">
          <p className="eyebrow">How it works</p>
          <h2 className="about-h2">Up and running in four steps</h2>
        </Reveal>
        <ol className="about-steps">
          {STEPS.map((step, i) => (
            <Reveal as="li" key={step.title} delay={i * 120}>
              <div className="about-step">
                <span className="about-step-no">{String(i + 1).padStart(2, '0')}</span>
                <span className="about-step-icon">
                  <Icon name={step.icon} size={22} />
                </span>
                <h3>{step.title}</h3>
                <p className="muted">{step.text}</p>
              </div>
            </Reveal>
          ))}
        </ol>
      </section>

      <section className="container about-section">
        <Reveal className="about-cta">
          <div className="about-cta-glow" aria-hidden="true" />
          <div className="about-cta-text">
            <h2>Bring order to your lab.</h2>
            <p>Fewer lost tools, no double orders, and a clear answer to “do we have one?”</p>
          </div>
          <HeroActions user={user} dark />
        </Reveal>
      </section>
    </div>
  );
}

function HeroActions({ user, dark = false }) {
  if (user) {
    return (
      <div className="about-actions">
        <Link to="/home" className="btn btn-primary btn-lg">
          Go to your labs <Icon name="arrow" size={16} />
        </Link>
      </div>
    );
  }

  return (
    <div className="about-actions">
      <Link to="/register" className="btn btn-primary btn-lg">
        Create a free account <Icon name="arrow" size={16} />
      </Link>
      <Link to="/login" className={`btn btn-lg ${dark ? 'btn-ghost-dark' : 'btn-secondary'}`}>
        Log in
      </Link>
    </div>
  );
}

/** Counts up from 0 the first time it scrolls into view. */
function CountUp({ to }) {
  const [ref, inView] = useInView(0.5);
  const [value, setValue] = useState(0);

  useEffect(() => {
    if (!inView) return undefined;
    if (window.matchMedia?.('(prefers-reduced-motion: reduce)').matches) {
      setValue(to);
      return undefined;
    }
    const duration = 900;
    const start = performance.now();
    let frame;
    const tick = (now) => {
      const progress = Math.min(1, (now - start) / duration);
      setValue(Math.round(to * (1 - Math.pow(1 - progress, 3))));
      if (progress < 1) frame = requestAnimationFrame(tick);
    };
    frame = requestAnimationFrame(tick);
    return () => cancelAnimationFrame(frame);
  }, [inView, to]);

  return (
    <span ref={ref} className="about-stat-value">
      {value}
    </span>
  );
}
