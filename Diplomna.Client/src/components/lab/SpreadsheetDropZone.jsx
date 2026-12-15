import { useEffect, useRef, useState } from 'react';

export const SPREADSHEET_EXTENSIONS = ['.csv', '.tsv', '.txt', '.xlsx', '.xlsm', '.xlsb', '.xls', '.ods'];
export const SPREADSHEET_COLUMNS = 'Name, Price, Description, Brand, ImgURL';

function hasFiles(event) {
  return [...(event.dataTransfer?.types ?? [])].includes('Files');
}

/**
 * Lets a file be dropped anywhere on the page. While a file is dragged over the window a full-screen
 * hint is shown; on drop `onFiles(files)` is called. With `disabled` (e.g. a dialog is open) drops are
 * ignored, but the browser still doesn't open the dropped file in place of the app.
 * `busyText` shows the same overlay while the file is being processed.
 */
export default function SpreadsheetDropZone({ sectorName, disabled, busyText, onFiles }) {
  const [dragging, setDragging] = useState(false);

  // The latest values, so the window listeners don't need to be re-attached on every render.
  const latest = useRef({ disabled, onFiles });
  useEffect(() => {
    latest.current = { disabled, onFiles };
  });

  useEffect(() => {
    // dragenter/dragleave fire for every element the pointer crosses, so count them.
    let depth = 0;

    function handleEnter(event) {
      if (!hasFiles(event)) return;
      event.preventDefault();
      depth += 1;
      if (!latest.current.disabled) setDragging(true);
    }

    function handleOver(event) {
      if (!hasFiles(event)) return;
      event.preventDefault();
      event.dataTransfer.dropEffect = latest.current.disabled ? 'none' : 'copy';
    }

    function handleLeave(event) {
      if (!hasFiles(event)) return;
      depth = Math.max(0, depth - 1);
      if (depth === 0) setDragging(false);
    }

    function handleDrop(event) {
      if (!hasFiles(event)) return;
      event.preventDefault();
      depth = 0;
      setDragging(false);
      const files = [...event.dataTransfer.files];
      if (!latest.current.disabled && files.length > 0) {
        latest.current.onFiles(files);
      }
    }

    window.addEventListener('dragenter', handleEnter);
    window.addEventListener('dragover', handleOver);
    window.addEventListener('dragleave', handleLeave);
    window.addEventListener('drop', handleDrop);
    return () => {
      window.removeEventListener('dragenter', handleEnter);
      window.removeEventListener('dragover', handleOver);
      window.removeEventListener('dragleave', handleLeave);
      window.removeEventListener('drop', handleDrop);
    };
  }, []);

  // A dialog opened mid-drag: hide the hint.
  useEffect(() => {
    if (disabled) setDragging(false);
  }, [disabled]);

  if (!dragging && !busyText) {
    return null;
  }

  return (
    <div className={`drop-overlay ${busyText ? 'busy' : ''}`} role="status" aria-live="polite">
      <div className="drop-overlay-box">
        {busyText ? (
          <>
            <span className="drop-overlay-spinner" aria-hidden="true" />
            <strong>{busyText}</strong>
            <span>Image links are being downloaded, this can take a moment.</span>
          </>
        ) : (
          <>
            <span className="drop-overlay-icon" aria-hidden="true">
              &#8681;
            </span>
            <strong>Drop to add to the to-buy list of &quot;{sectorName}&quot;</strong>
            <span>CSV, Excel (.xlsx, .xls) or OpenDocument (.ods)</span>
            <span className="drop-overlay-columns">Columns: {SPREADSHEET_COLUMNS}</span>
          </>
        )}
      </div>
    </div>
  );
}
