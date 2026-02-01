import { Router } from "express";
import { db } from "@workspace/db";
import { languagesTable } from "@workspace/db/schema";
import { eq } from "drizzle-orm";

const router = Router();

// GET /api/languages
router.get("/", async (_req, res) => {
  const languages = await db
    .select()
    .from(languagesTable)
    .where(eq(languagesTable.isActive, true));
  res.json(languages);
});

export default router;
