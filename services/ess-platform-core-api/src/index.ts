import { buildPlatformCoreApp } from "./app.js";

const { app, env } = await buildPlatformCoreApp();
await app.listen({ port: env.PORT, host: env.HOST });
app.log.info(`ESS Platform Core API listening on http://${env.HOST}:${env.PORT}`);
