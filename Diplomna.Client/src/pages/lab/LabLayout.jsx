import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link, NavLink, Outlet, useParams, useSearchParams } from 'react-router-dom';

import { ApiError } from '../../api/client.js';
import { sectorsApi } from '../../api/inventoryApi.js';
import { labsApi } from '../../api/labsApi.js';
import Alert from '../../components/Alert.jsx';
import { RestrictionBadge, RoleBadge } from '../../components/Badge.jsx';
import Loading from '../../components/Loading.jsx';
import AutoBuyPanel from '../../components/lab/AutoBuyPanel.jsx';
import ToBuyPanel from '../../components/lab/ToBuyPanel.jsx';
import { useNotifications } from '../../context/NotificationsContext.jsx';

/**
 * Frame for everything inside one lab: title, tabs (Inventory / Members / Settings)
 * and the to-buy list with the autobuy settings under it, which stay visible on the right on every tab.
 *
 * The tabs get shared state through the outlet context (see useLab()).
 */
export default function LabLayout() {
  const { labId } = useParams();
  const [searchParams] = useSearchParams();
  // The sector open on the Inventory tab (?sector=3); the autobuy panel follows it.
  const openSectorId = Number(searchParams.get('sector')) || null;
  const { refreshUnread } = useNotifications();
  const [lab, setLab] = useState(null);
  const [sectors, setSectors] = useState(null);
  const [loadError, setLoadError] = useState(null);

  // Bumped when items change (e.g. something was bought) so the inventory reloads,
  // and when something is added to the to-buy list so the panel reloads.
  const [itemsVersion, setItemsVersion] = useState(0);
  const [toBuyVersion, setToBuyVersion] = useState(0);

  const reloadLab = useCallback(async () => {
    try {
      setLab(await labsApi.get(labId));
      setLoadError(null);
    } catch (err) {
      setLoadError(err instanceof ApiError ? err.message : 'Could not load the lab.');
    }
  }, [labId]);

  const reloadSectors = useCallback(async () => {
    try {
      setSectors(await sectorsApi.getAll(labId));
    } catch {
      setSectors((current) => current ?? []);
    }
  }, [labId]);

  useEffect(() => {
    setLab(null);
    setSectors(null);
    reloadLab();
    reloadSectors();
  }, [reloadLab, reloadSectors]);

  const context = useMemo(
    () => ({
      labId,
      lab,
      reloadLab,
      sectors: sectors ?? [],
      reloadSectors,
      itemsVersion,
      itemsChanged: () => {
        setItemsVersion((v) => v + 1);
        reloadSectors();
      },
      toBuyVersion,
      toBuyChanged: () => {
        setToBuyVersion((v) => v + 1);
        reloadSectors();
      },
    }),
    [labId, lab, reloadLab, sectors, reloadSectors, itemsVersion, toBuyVersion],
  );

  if (loadError) {
    return (
      <div className="container">
        <Alert>{loadError}</Alert>
        <Link to="/labs">&larr; Back to labs</Link>
      </div>
    );
  }

  if (!lab || !sectors) {
    return <Loading />;
  }

  return (
    <div className="container container-wide">
      <Link to="/labs" className="back-link">
        &larr; All labs
      </Link>

      <div className="page-header">
        <div className="lab-title">
          <h1>{lab.name}</h1>
          <div className="badge-row">
            <RestrictionBadge isRestricted={lab.isRestricted} />
            <span className="muted">Your role:</span>
            <RoleBadge role={lab.myRole} />
          </div>
        </div>
      </div>

      {lab.description && <p className="lab-description">{lab.description}</p>}

      <nav className="tabs" aria-label="Lab sections">
        <NavLink to="" end className="tab">
          Inventory
        </NavLink>
        <NavLink to="members" className="tab">
          Members <span className="tab-count">{lab.members.length}</span>
        </NavLink>
        <NavLink to="settings" className="tab">
          Settings
        </NavLink>
      </nav>

      <div className="lab-workspace">
        <div className="lab-main">
          <Outlet context={context} />
        </div>

        <aside className="lab-aside">
          <ToBuyPanel
            labId={labId}
            sectors={sectors}
            version={toBuyVersion}
            onBought={() => {
              context.itemsChanged();
              // The buyer gets a notification with a Revert button.
              refreshUnread();
            }}
            onRemoved={reloadSectors}
          />
          <AutoBuyPanel
            labId={labId}
            lab={lab}
            sectors={sectors}
            openSectorId={openSectorId}
            // Item changes (bought, piece condition changed) change what an autobuy would replace.
            version={itemsVersion}
          />
        </aside>
      </div>
    </div>
  );
}
