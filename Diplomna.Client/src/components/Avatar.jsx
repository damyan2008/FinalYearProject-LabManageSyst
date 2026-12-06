import { initials } from '../utils/format.js';

/** A round badge with the person's initials. size: "sm" | "md" | "lg". */
export default function Avatar({ name, size = 'md' }) {
  return (
    <span className={`avatar avatar-${size}`} aria-hidden="true">
      {initials(name)}
    </span>
  );
}
