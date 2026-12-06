import { useOutletContext } from 'react-router-dom';

/**
 * Shared state of the lab that is open (provided by LabLayout):
 * { labId, lab, reloadLab, sectors, reloadSectors, itemsVersion, itemsChanged, toBuyVersion, toBuyChanged }
 */
export function useLab() {
  return useOutletContext();
}
