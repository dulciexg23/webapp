import { Router } from "express";
import { db } from "@workspace/db";
import { poisTable, translationsTable, audioFilesTable } from "@workspace/db/schema";
import { eq, and, sql } from "drizzle-orm";

const router = Router();

// Tính khoảng cách Haversine (mét)
function haversineDistance(lat1: number, lng1: number, lat2: number, lng2: number): number {
  const R = 6371000;
  const dLat = ((lat2 - lat1) * Math.PI) / 180;
  const dLng = ((lng2 - lng1) * Math.PI) / 180;
  const a =
    Math.sin(dLat / 2) ** 2 +
    Math.cos((lat1 * Math.PI) / 180) *
      Math.cos((lat2 * Math.PI) / 180) *
      Math.sin(dLng / 2) ** 2;
  return R * 2 * Math.atan2(Math.sqrt(a), Math.sqrt(1 - a));
}

// GET /api/pois/nearby  (phải đứng trước /:id)
router.get("/nearby", async (req, res) => {
  const lat = parseFloat(req.query.lat as string);
  const lng = parseFloat(req.query.lng as string);
  const radius = parseFloat((req.query.radius as string) ?? "50");
  const languageCode = (req.query.languageCode as string) ?? "vi";

  if (isNaN(lat) || isNaN(lng)) {
    res.status(400).json({ error: "lat và lng là bắt buộc" });
    return;
  }

  const pois = await db.query.poisTable.findMany({
    where: eq(poisTable.isActive, true),
  });

  const nearby = [];
  for (const poi of pois) {
    const dist = haversineDistance(lat, lng, poi.lat, poi.lng);
    if (dist <= radius) {
      const translation = await db.query.translationsTable.findFirst({
        where: and(
          eq(translationsTable.poiId, poi.id),
          eq(translationsTable.languageCode, languageCode)
        ),
      });
      const audio = await db.query.audioFilesTable.findFirst({
        where: and(
          eq(audioFilesTable.poiId, poi.id),
          eq(audioFilesTable.languageCode, languageCode)
        ),
      });
      nearby.push({
        ...poi,
        distance: Math.round(dist),
        narrativeText: translation?.narrativeText ?? null,
        audioUrl: audio?.fileUrl ?? null,
      });
    }
  }

  nearby.sort((a, b) => a.priority - b.priority || a.distance - b.distance);
  res.json(nearby);
});

// GET /api/pois/qr/:qrCode
router.get("/qr/:qrCode", async (req, res) => {
  const poi = await db.query.poisTable.findFirst({
    where: eq(poisTable.qrCode, req.params.qrCode),
  });
  if (!poi) {
    res.status(404).json({ error: "Không tìm thấy POI với mã QR này" });
    return;
  }
  const translations = await db.query.translationsTable.findMany({
    where: eq(translationsTable.poiId, poi.id),
  });
  const audioFiles = await db.query.audioFilesTable.findMany({
    where: eq(audioFilesTable.poiId, poi.id),
  });
  res.json({ ...poi, translations, audioFiles });
});

// GET /api/pois
router.get("/", async (req, res) => {
  const tourId = req.query.tourId ? parseInt(req.query.tourId as string) : undefined;
  const conditions = [];
  if (tourId) conditions.push(eq(poisTable.tourId, tourId));

  const pois = conditions.length
    ? await db.select().from(poisTable).where(and(...conditions))
    : await db.select().from(poisTable);
  res.json(pois);
});

// GET /api/pois/:id
router.get("/:id", async (req, res) => {
  const id = parseInt(req.params.id);
  const poi = await db.query.poisTable.findFirst({ where: eq(poisTable.id, id) });
  if (!poi) {
    res.status(404).json({ error: "Không tìm thấy POI" });
    return;
  }
  const translations = await db.query.translationsTable.findMany({
    where: eq(translationsTable.poiId, id),
  });
  const audioFiles = await db.query.audioFilesTable.findMany({
    where: eq(audioFilesTable.poiId, id),
  });
  res.json({ ...poi, translations, audioFiles });
});

// POST /api/pois
router.post("/", async (req, res) => {
  const [poi] = await db.insert(poisTable).values(req.body).returning();
  res.status(201).json(poi);
});

// PUT /api/pois/:id
router.put("/:id", async (req, res) => {
  const id = parseInt(req.params.id);
  const [poi] = await db
    .update(poisTable)
    .set({ ...req.body, updatedAt: new Date() })
    .where(eq(poisTable.id, id))
    .returning();
  if (!poi) {
    res.status(404).json({ error: "Không tìm thấy POI" });
    return;
  }
  res.json(poi);
});

// DELETE /api/pois/:id
router.delete("/:id", async (req, res) => {
  const id = parseInt(req.params.id);
  await db.delete(poisTable).where(eq(poisTable.id, id));
  res.status(204).send();
});

export default router;
