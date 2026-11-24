import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";

export default defineConfig({
  plugins: [react() as any],
  server: {
    port: 4101,
    proxy: {
      "/api": "http://localhost:4100",
      "/assets_store": "http://localhost:4100",
      "/site-preview": "http://localhost:4100"
    }
  },
  build: {
    outDir: "dist",
    emptyOutDir: true
  }
});
