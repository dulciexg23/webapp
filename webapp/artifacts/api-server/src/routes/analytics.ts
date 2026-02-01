import { Router } from "express";
import { db } from "@workspace/db";
import { historyTable, poisTable, toursTable, audioFilesTable } from "@workspace/db/schema";
import { sql, desc, count, avg } from "drizzle-orm";

const router = Router();

// GET /api/analytics/top-pois
router.get("/top-pois", async (req, res) => {
  const limit = parseInt((req.query.limit as string) ?? "10");
  const rows = await db
    .select({
      poiId: historyTable.poiId,
      poiName: poisTable.name,
      totalPlays: count(historyTable.id),
      avgListenDuration: avg(historyTable.listenDurationSeconds),
    })
    .from(historyTable)
    .leftJoin(poisTable, sql`${historyTable.poiId} = ${poisTable.id}`)
    .groupBy(historyTable.poiId, poisTable.name)
    .orderBy(desc(count(historyTable.id)))
    .limit(limit);
  res.json(rows);
});

// GET /api/analytics/summary
router.get("/summary", async (_req, res) => {
  const [[totalPoisRow], [totalPlaysRow], [totalToursRow], [totalAudioRow], topLangRow] =
    await Promise.all([
      db.select({ value: count() }).from(poisTable),
      db.select({ value: count() }).from(historyTable),
      db.select({ value: count() }).from(toursTable),
      db.select({ value: count() }).from(audioFilesTable),
      db
        .select({
          languageCode: historyTable.languageCode,
          total: count(historyTable.id),
        })
        .from(historyTable)
        .groupBy(historyTable.languageCode)
        .orderBy(desc(count(historyTable.id)))
        .limit(1),
    ]);

  const [avgRow] = await db
    .select({ value: avg(historyTable.listenDurationSeconds) })
    .from(historyTable);

  res.json({
    totalPois: Number(totalPoisRow.value),
    totalPlays: Number(totalPlaysRow.value),
    totalTours: Number(totalToursRow.value),
    totalAudioFiles: Number(totalAudioRow.value),
    topLanguage: topLangRow[0]?.languageCode ?? null,
    avgListenDuration: avgRow?.value ? parseFloat(String(avgRow.value)) : 0,
  });
});

export default router;
