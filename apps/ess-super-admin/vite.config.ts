import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";

const coreApiTarget = process.env.ESS_CORE_API_URL || "http://127.0.0.1:4250";

export default defineConfig({
  plugins: [react()],
  server: {
    host: "127.0.0.1",
    port: 3300,
    strictPort: true,
    proxy: {
      "/v1": { target: coreApiTarget, changeOrigin: true },
      "/health": { target: coreApiTarget, changeOrigin: true },
    },
  },
  preview: {
    host: "127.0.0.1",
    port: 3300,
    strictPort: true,
    proxy: {
      "/v1": { target: coreApiTarget, changeOrigin: true },
      "/health": { target: coreApiTarget, changeOrigin: true },
    },
  },
});
