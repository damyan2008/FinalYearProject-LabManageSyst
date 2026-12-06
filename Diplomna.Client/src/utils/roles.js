// Lab roles as the API sends them, highest first.
export const ROLE_ORDER = ['Owner', 'Administrator', 'Member'];

const ROLE_LABELS = {
  Owner: 'Owner',
  Administrator: 'Admin',
  Member: 'Member',
};

export function roleLabel(role) {
  return ROLE_LABELS[role] ?? role;
}

export function sortRoles(roles) {
  return [...roles].sort((a, b) => ROLE_ORDER.indexOf(a) - ROLE_ORDER.indexOf(b));
}
