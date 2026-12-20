import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// Интерфейс в разработке живёт на 5173, а запросы к /api уходят
// на приложение ASP.NET Core. Собранные файлы кладутся в wwwroot
// сервера, чтобы приложение можно было развернуть одной программой.
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api': {
        target: 'http://localhost:5080',
        changeOrigin: true,
      },
    },
  },
  build: {
    outDir: '../src/ProblemConverter.Api/wwwroot',
    emptyOutDir: true,
  },
});
