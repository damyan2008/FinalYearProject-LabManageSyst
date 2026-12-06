import { useState } from 'react';

import { initials } from '../utils/format.js';

/** The item's picture, or a tile with its initials when there is none (or it fails to load). */
export default function ItemImage({ src, name, className = '' }) {
  // Remember which URL failed, so a new URL gets a fresh try.
  const [failedSrc, setFailedSrc] = useState(null);

  if (!src || failedSrc === src) {
    return (
      <div className={`item-image item-image-empty ${className}`} aria-hidden="true">
        {initials(name)}
      </div>
    );
  }

  return <img className={`item-image ${className}`} src={src} alt="" loading="lazy" onError={() => setFailedSrc(src)} />;
}
