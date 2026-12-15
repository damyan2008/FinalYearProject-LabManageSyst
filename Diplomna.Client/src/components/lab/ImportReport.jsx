import { useState } from 'react';

import Alert from '../Alert.jsx';

const SHOWN_LINES = 10;

function plural(count, one, many) {
  return `${count} ${count === 1 ? one : many}`;
}

/** A list that shows the first few lines and a "Show all" button for the rest. */
function IssueList({ type, title, lines }) {
  const [expanded, setExpanded] = useState(false);

  if (lines.length === 0) {
    return null;
  }

  const shown = expanded ? lines : lines.slice(0, SHOWN_LINES);
  return (
    <div className="import-report-section">
      <Alert type={type} messages={shown}>
        {title}
      </Alert>
      {lines.length > SHOWN_LINES && (
        <button type="button" className="btn btn-secondary btn-sm" onClick={() => setExpanded((v) => !v)}>
          {expanded ? 'Show less' : `Show all ${lines.length}`}
        </button>
      )}
    </div>
  );
}

/**
 * What happened to a dropped spreadsheet:
 *  - `failure`: the whole file was rejected (nothing added) and why;
 *  - `result`: how many rows were added, which rows were not (and why), and warnings
 *    about the file (ignored columns, other sheets, ...) and about added rows (no image, price 0).
 */
export default function ImportReport({ report, onClose }) {
  const { fileName, result, failure } = report;

  const skipped = result?.skippedRows.map((r) => `Row ${r.row}: ${r.message}`) ?? [];
  const warnings = [
    ...(result?.notices ?? []),
    ...(result?.warnings.map((r) => `Row ${r.row}: ${r.message}`) ?? []),
  ];

  return (
    <section className="import-report" aria-label={`Import of ${fileName}`}>
      <div className="import-report-head">
        <strong>Import of &quot;{fileName}&quot;</strong>
        <button type="button" className="icon-only" onClick={onClose} aria-label="Close the import report" title="Close">
          &times;
        </button>
      </div>

      {failure && (
        <Alert messages={[failure]}>The file was rejected. Nothing was added.</Alert>
      )}

      {result && result.addedCount > 0 && (
        <Alert type="success">
          Added {plural(result.addedCount, 'item', 'items')} to the to-buy list of &quot;{result.sectorName}&quot;.
        </Alert>
      )}

      {result && result.addedCount === 0 && (
        <Alert>Nothing was added: none of the rows could be used.</Alert>
      )}

      <IssueList type="error" title={`Not added (${plural(skipped.length, 'row', 'rows')}):`} lines={skipped} />
      <IssueList type="warning" title={`Warnings (${warnings.length}):`} lines={warnings} />
    </section>
  );
}
