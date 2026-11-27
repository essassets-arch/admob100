import type { FastifyInstance } from "fastify";
import { z } from "zod";
import type { ICarromStore } from "../../store/dataStore.js";

const PageQuerySchema = z.object({
  limit: z.coerce.number().int().min(1).max(50).default(25),
  offset: z.coerce.number().int().min(0).max(5000).default(0),
});

export function registerLeaderboardRoutes(app: FastifyInstance, store: ICarromStore) {
  app.get("/v1/leaderboards/global", async (req, reply) => {
    const q = PageQuerySchema.safeParse(req.query);
    if (!q.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "limit must be 1..50 and offset >= 0.",
        requestId: req.id,
      });
    }
    const result = await store.getLeaderboard({
      limit: q.data.limit,
      offset: q.data.offset,
    });
    return reply.send({
      scope: "global",
      limit: q.data.limit,
      offset: q.data.offset,
      total: result.total,
      entries: result.entries,
    });
  });

  app.get("/v1/leaderboards/country/:code", async (req, reply) => {
    const params = req.params as { code?: string };
    const code = (params.code ?? "").trim().toUpperCase();
    if (!/^[A-Z]{2}$/.test(code)) {
      return reply.code(400).send({
        statusCode: 400,
        code: "INVALID_COUNTRY",
        message: "Country code must be ISO-3166 alpha-2 (e.g., IN, US, JP).",
        requestId: req.id,
      });
    }
    const q = PageQuerySchema.safeParse(req.query);
    if (!q.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "limit must be 1..50 and offset >= 0.",
        requestId: req.id,
      });
    }
    const result = await store.getLeaderboard({
      countryCode: code,
      limit: q.data.limit,
      offset: q.data.offset,
    });
    return reply.send({
      scope: `country:${code}`,
      limit: q.data.limit,
      offset: q.data.offset,
      total: result.total,
      entries: result.entries,
    });
  });
}
