import { Navigate, Route, Routes } from 'react-router-dom';

import Layout from './components/Layout.jsx';
import Loading from './components/Loading.jsx';
import ProtectedRoute from './components/ProtectedRoute.jsx';
import PublicOnlyRoute from './components/PublicOnlyRoute.jsx';
import { useAuth } from './context/AuthContext.jsx';
import AboutPage from './pages/AboutPage.jsx';
import CreateLabPage from './pages/CreateLabPage.jsx';
import EditProfilePage from './pages/EditProfilePage.jsx';
import HomePage from './pages/HomePage.jsx';
import LabInventoryPage from './pages/lab/LabInventoryPage.jsx';
import LabLayout from './pages/lab/LabLayout.jsx';
import LabMembersPage from './pages/lab/LabMembersPage.jsx';
import LabSettingsPage from './pages/lab/LabSettingsPage.jsx';
import LabsPage from './pages/LabsPage.jsx';
import LoginPage from './pages/LoginPage.jsx';
import NotificationsPage from './pages/NotificationsPage.jsx';
import ProfilePage from './pages/ProfilePage.jsx';
import RegisterPage from './pages/RegisterPage.jsx';

/** "/" shows the About page to visitors; logged-in users go straight to their home page. */
function RootPage() {
  const { user, isLoading } = useAuth();

  if (isLoading) {
    return <Loading />;
  }

  return user ? <Navigate to="/home" replace /> : <AboutPage />;
}

export default function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route path="/" element={<RootPage />} />
        <Route path="/about" element={<AboutPage />} />

        {/* Only for logged-out users. Logged-in users get sent to /home. */}
        <Route element={<PublicOnlyRoute />}>
          <Route path="/login" element={<LoginPage />} />
          <Route path="/register" element={<RegisterPage />} />
        </Route>

        {/* Needs a valid auth cookie, otherwise -> /login */}
        <Route element={<ProtectedRoute />}>
          <Route path="/home" element={<HomePage />} />
          <Route path="/profile" element={<ProfilePage />} />
          <Route path="/profile/edit" element={<EditProfilePage />} />
          <Route path="/labs" element={<LabsPage />} />
          <Route path="/labs/new" element={<CreateLabPage />} />
          <Route path="/labs/:labId" element={<LabLayout />}>
            <Route index element={<LabInventoryPage />} />
            <Route path="members" element={<LabMembersPage />} />
            <Route path="settings" element={<LabSettingsPage />} />
          </Route>
          <Route path="/notifications" element={<NotificationsPage />} />
        </Route>

        <Route path="*" element={<Navigate to="/" replace />} />
      </Route>
    </Routes>
  );
}
