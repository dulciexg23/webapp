import { Router } from "express";
import { db } from "@workspace/db";
import { translationsTable } from "@workspace/db/schema";
import { eq, and } from "drizzle-orm";

const router = Router();

// GET /api/translations?poiId=...
router.get("/", async (req, res) => {
  const poiId = parseInt(req.query.poiId as string);
  if (isNaN(poiId)) {
    res.status(400).json({ error: "poiId là bắt buộc" });
    return;
  }
  const translations = await db
    .select()
    .from(translationsTable)
    .where(eq(translationsTable.poiId, poiId));
  res.json(translations);
});

// POST /api/translations
router.post("/", async (req, res) => {
  const [translation] = await db.insert(translationsTable).values(req.body).returning();
  res.status(201).json(translation);
});

// PUT /api/translations/:id
router.put("/:id", async (req, res) => {
  const id = parseInt(req.params.id);
  const [translation] = await db
    .update(translationsTable)
    .set({ ...req.body, updatedAt: new Date() })
    .where(eq(translationsTable.id, id))
    .returning();
  if (!translation) {
    res.status(404).json({ error: "Không tìm thấy bản dịch" });
    return;
  }
  res.json(translation);
});

// DELETE /api/translations/:id
router.delete("/:id", async (req, res) => {
  const id = parseInt(req.params.id);
  await db.delete(translationsTable).where(eq(translationsTable.id, id));
  res.status(204).send();
});

export default router;
