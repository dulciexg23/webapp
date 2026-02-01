import { Router } from "express";
import { db } from "@workspace/db";
import { historyTable } from "@workspace/db/schema";

const router = Router();

// POST /api/history
router.post("/", async (req, res) => {
  const [record] = await db.insert(historyTable).values(req.body).returning();
  res.status(201).json(record);
});

export default router;
