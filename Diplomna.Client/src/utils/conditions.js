// Item conditions, from best to worst (same order as the backend ItemCondition enum).
export const CONDITIONS = ['New', 'Good', 'Bad', 'Broken', 'Unusable'];

export const CONDITION_TONES = {
  New: 'production',
  Good: 'development',
  Bad: 'mock',
  Broken: 'danger',
  Unusable: 'dark',
};

/** Broken and Unusable pieces stay listed but don't count towards the quantity. */
export function isUsable(condition) {
  return condition !== 'Broken' && condition !== 'Unusable';
}
