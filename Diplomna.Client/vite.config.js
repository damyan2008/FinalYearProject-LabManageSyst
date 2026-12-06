import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// The ASP.NET backend runs on http://localhost:5181 (see Diplomna.API/Properties/launchSettings.json).
// Proxying /api keeps the frontend and backend on the same origin in development,
// so the auth cookie just works without CORS.
const backendUrl = 'http://localhost:5181';

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      // Uploaded item images are served by the backend too.
      '/uploads': {
        target: backendUrl,
        changeOrigin: false,
      },
      '/api': {
        target: backendUrl,
        changeOrigin: false,
      },
    },
  },
  build: {
    // `npm run build` puts the app where ASP.NET serves static files from.
    outDir: '../Diplomna.API/wwwroot',
    emptyOutDir: true,
  },
});
