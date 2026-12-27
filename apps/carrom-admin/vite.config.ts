import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";

const apiTarget = process.env.CARROM_API_PROXY_TARGET || "http://127.0.0.1:4201";

export default defineConfig({
  plugins: [react()],
  server: {
    host: "127.0.0.1",
    port: 3310,
    strictPort: true,
    proxy: {
      "/v1": {
        target: apiTarget,
        changeOrigin: false,
        ws: true,
      },
      "/health": {
        target: apiTarget,
        changeOrigin: false,
      },
    },
  },
});
