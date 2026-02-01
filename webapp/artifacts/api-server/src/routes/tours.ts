import { Router } from "express";
import { db } from "@workspace/db";
import { toursTable, poisTable } from "@workspace/db/schema";
import { eq, count } from "drizzle-orm";

const router = Router();

// GET /api/tours
router.get("/", async (_req, res) => {
  const tours = await db.select().from(toursTable);
  const result = await Promise.all(
    tours.map(async (tour) => {
      const [{ value }] = await db
        .select({ value: count() })
        .from(poisTable)
        .where(eq(poisTable.tourId, tour.id));
      return { ...tour, totalPois: Number(value) };
    })
  );
  res.json(result);
});

// GET /api/tours/:id
router.get("/:id", async (req, res) => {
  const id = parseInt(req.params.id);
  const tour = await db.query.toursTable.findFirst({ where: eq(toursTable.id, id) });
  if (!tour) {
    res.status(404).json({ error: "Không tìm thấy tour" });
    return;
  }
  const pois = await db.select().from(poisTable).where(eq(poisTable.tourId, id));
  res.json({ ...tour, pois, totalPois: pois.length });
});

// POST /api/tours
router.post("/", async (req, res) => {
  const [tour] = await db.insert(toursTable).values(req.body).returning();
  res.status(201).json({ ...tour, totalPois: 0 });
});

// PUT /api/tours/:id
router.put("/:id", async (req, res) => {
  const id = parseInt(req.params.id);
  const [tour] = await db
    .update(toursTable)
    .set({ ...req.body, updatedAt: new Date() })
    .where(eq(toursTable.id, id))
    .returning();
  if (!tour) {
    res.status(404).json({ error: "Không tìm thấy tour" });
    return;
  }
  res.json(tour);
});

// DELETE /api/tours/:id
router.delete("/:id", async (req, res) => {
  const id = parseInt(req.params.id);
  await db.delete(toursTable).where(eq(toursTable.id, id));
  res.status(204).send();
});

export default router;
