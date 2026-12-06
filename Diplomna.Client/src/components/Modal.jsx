import { useEffect, useRef } from 'react';

/**
 * A centered dialog over a dimmed page. Closes on Escape or a click on the backdrop.
 * size: "md" (default) or "lg" for wider content.
 */
export default function Modal({ title, onClose, children, labelledBy = 'modal-title', size = 'md' }) {
  const dialogRef = useRef(null);

  // Keep the latest onClose without re-running the setup below on every parent render.
  const onCloseRef = useRef(onClose);
  onCloseRef.current = onClose;

  useEffect(() => {
    function handleKeyDown(event) {
      if (event.key === 'Escape') {
        onCloseRef.current();
      }
    }

    document.addEventListener('keydown', handleKeyDown);
    dialogRef.current?.focus();

    // Stop the page behind from scrolling while the dialog is open.
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';

    return () => {
      document.removeEventListener('keydown', handleKeyDown);
      document.body.style.overflow = previousOverflow;
    };
  }, []);

  return (
    <div className="modal-backdrop" onMouseDown={(event) => event.target === event.currentTarget && onClose()}>
      <div
        className={`modal modal-${size}`}
        role="dialog"
        aria-modal="true"
        aria-labelledby={labelledBy}
        tabIndex={-1}
        ref={dialogRef}
      >
        <div className="modal-header">
          {title && <h2 id={labelledBy}>{title}</h2>}
          <button type="button" className="modal-close" onClick={onClose} aria-label="Close">
            &times;
          </button>
        </div>
        {children}
      </div>
    </div>
  );
}
