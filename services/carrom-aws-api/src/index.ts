import { buildCarromApp } from "./app.js";

async function main() {
  const { app, env } = await buildCarromApp();

  const shutdown = async (signal: string) => {
    app.log.info({ signal }, "Graceful shutdown initiated");
    try {
      await app.close();
      process.exit(0);
    } catch (err) {
      app.log.error({ err }, "Error during graceful shutdown");
      process.exit(1);
    }
  };

  process.on("SIGTERM", () => void shutdown("SIGTERM"));
  process.on("SIGINT", () => void shutdown("SIGINT"));

  await app.listen({ port: env.PORT, host: env.HOST });
  app.log.info(`Carrom Clash AWS API listening on http://${env.HOST}:${env.PORT}`);
}

main().catch((err) => {
  console.error("Failed to start Carrom Clash AWS API:", err);
  process.exit(1);
});
