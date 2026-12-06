/**
 * Split layout for the login / register pages: an orange brand panel and a white form card.
 */
export default function AuthShell({ children }) {
  return (
    <div className="auth-split">
      <section className="auth-panel">
        <p className="eyebrow">Lab Manager</p>
        <h2 className="auth-panel-title">Know what is in your lab, and who changed it.</h2>
        <ul className="auth-panel-list">
          <li>Track equipment and consumables</li>
          <li>Plan purchases with a shared to-buy list</li>
          <li>Invite your team and manage roles</li>
        </ul>
      </section>

      <section className="auth-form-side">{children}</section>
    </div>
  );
}
