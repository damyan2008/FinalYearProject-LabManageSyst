/**
 * A message box. `type` is "error" or "success".
 * `messages` are extra lines, e.g. general errors that don't belong to one field.
 */
export default function Alert({ type = 'error', children, messages = [] }) {
  if (!children && messages.length === 0) {
    return null;
  }

  return (
    <div className={`alert alert-${type}`} role={type === 'error' ? 'alert' : 'status'}>
      {children && <p>{children}</p>}
      {messages.length > 0 && (
        <ul>
          {messages.map((message) => (
            <li key={message}>{message}</li>
          ))}
        </ul>
      )}
    </div>
  );
}
