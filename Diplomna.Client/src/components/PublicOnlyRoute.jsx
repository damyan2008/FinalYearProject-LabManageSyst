import { Navigate, Outlet, useLocation } from 'react-router-dom';

import { useAuth } from '../context/AuthContext.jsx';
import Loading from './Loading.jsx';

export default function PublicOnlyRoute() {
  const { user, isLoading } = useAuth();
  const location = useLocation();

  if (isLoading) {
    return <Loading />;
  }

  if (user) {
    const target = location.state?.from?.pathname ?? '/home';
    return <Navigate to={target} replace />;
  }

  return <Outlet />;
}
