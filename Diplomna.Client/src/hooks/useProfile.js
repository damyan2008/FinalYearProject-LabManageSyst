import { useEffect, useState } from 'react';

import { accountApi } from '../api/accountApi.js';

/** Loads the current user's profile (details + labs). */
export default function useProfile() {
  const [profile, setProfile] = useState(null);
  const [error, setError] = useState(null);

  useEffect(() => {
    let ignore = false;

    accountApi
      .getProfile()
      .then((data) => !ignore && setProfile(data))
      .catch((err) => !ignore && setError(err.message ?? 'Could not load your profile.'));

    return () => {
      ignore = true;
    };
  }, []);

  return { profile, error, isLoading: !profile && !error };
}
