import type { FastifyInstance } from "fastify";
import { z } from "zod";
import type { IInkClashStore } from "../../store/dataStore.js";

const LeaderboardQuerySchema = z
  .object({
    tab: z.enum(["elo", "bsi", "country"]).default("elo"),
    country: z
      .string()
      .regex(/^[A-Za-z]{2}$/)
      .optional(),
    limit: z.coerce.number().int().min(1).max(50).default(25),
    offset: z.coerce.number().int().min(0).max(1000).default(0),
  })
  .strict();

export function registerLeaderboardRoutes(app: FastifyInstance, store: IInkClashStore): void {
  app.get("/v1/leaderboards", async (req, reply) => {
    const parsed = LeaderboardQuerySchema.safeParse(req.query ?? {});
    if (!parsed.success) {
      return reply.code(400).send({
        statusCode: 400,
        code: "VALIDATION_ERROR",
        message: "Invalid leaderboard query (tab must be elo|bsi|country, limit 1..50).",
        requestId: req.id,
      });
    }

    const { tab, country, limit, offset } = parsed.data;
    const page = await store.getLeaderboard(tab, country, limit, offset);
    return reply.code(200).send({
      tab,
      country: country?.toUpperCase() ?? null,
      limit,
      offset,
      total: page.total,
      items: page.items,
    });
  });
}
