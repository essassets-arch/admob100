import { buildApp } from "./app.js";

async function main() {
  const { app, env, hub } = await buildApp();
  let shuttingDown = false;

  const shutdown = async (signal: string) => {
    if (shuttingDown) return;
    shuttingDown = true;
    app.log.info({ signal, nodeId: hub.nodeId, coordinatorMode: hub.coordinatorMode }, "Graceful SIGTERM drain initiated");
    try {
      await hub.drainAndClose();
      await app.close();
    } finally {
      process.exit(0);
    }
  };
  process.on("SIGTERM", () => void shutdown("SIGTERM"));
  process.on("SIGINT", () => void shutdown("SIGINT"));

  await app.listen({ port: env.PORT, host: env.HOST });
  app.log.info(
    { coordinatorMode: hub.coordinatorMode, nodeId: hub.nodeId },
    `InkClash AWS API listening on http://${env.HOST}:${env.PORT} (${env.NODE_ENV})`,
  );
}

main().catch((err) => {
  console.error("Failed to start InkClash AWS API:", err);
  process.exit(1);
});
