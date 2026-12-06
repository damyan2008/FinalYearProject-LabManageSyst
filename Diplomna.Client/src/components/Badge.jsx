import { CONDITION_TONES } from '../utils/conditions.js';
import { roleLabel } from '../utils/roles.js';

/**
 * Small pill. `tone` picks the colour from the design system:
 * neutral | production (green) | development (blue) | integrated (purple) | mock (yellow) | primary (orange)
 * | danger (red) | dark (grey on dark)
 */
export default function Badge({ tone = 'neutral', children }) {
  return <span className={`badge badge-${tone}`}>{children}</span>;
}

const ROLE_TONES = {
  Owner: 'primary',
  Administrator: 'integrated',
  Member: 'neutral',
};

export function RoleBadge({ role }) {
  return <Badge tone={ROLE_TONES[role] ?? 'neutral'}>{roleLabel(role)}</Badge>;
}

/** e.g. "Good" or "Good × 3" */
export function ConditionBadge({ condition, count }) {
  return (
    <Badge tone={CONDITION_TONES[condition] ?? 'neutral'}>
      {condition}
      {count !== undefined && ` × ${count}`}
    </Badge>
  );
}

export function RestrictionBadge({ isRestricted }) {
  return isRestricted ? <Badge tone="mock">Restricted</Badge> : <Badge>Unrestricted</Badge>;
}
