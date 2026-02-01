import { Router } from "express";
import { db } from "@workspace/db";
import { audioFilesTable } from "@workspace/db/schema";
import { eq, and } from "drizzle-orm";

const router = Router();

// GET /api/audio?poiId=...&languageCode=...
router.get("/", async (req, res) => {
  const poiId = req.query.poiId ? parseInt(req.query.poiId as string) : undefined;
  const languageCode = req.query.languageCode as string | undefined;

  const conditions = [];
  if (poiId) conditions.push(eq(audioFilesTable.poiId, poiId));
  if (languageCode) conditions.push(eq(audioFilesTable.languageCode, languageCode));

  const files = conditions.length
    ? await db.select().from(audioFilesTable).where(and(...conditions))
    : await db.select().from(audioFilesTable);
  res.json(files);
});

// POST /api/audio
router.post("/", async (req, res) => {
  const [file] = await db.insert(audioFilesTable).values(req.body).returning();
  res.status(201).json(file);
});

// DELETE /api/audio/:id
router.delete("/:id", async (req, res) => {
  const id = parseInt(req.params.id);
  await db.delete(audioFilesTable).where(eq(audioFilesTable.id, id));
  res.status(204).send();
});

export default router;
