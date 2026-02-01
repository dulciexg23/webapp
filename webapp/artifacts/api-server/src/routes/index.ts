import { Router, type IRouter } from "express";
import healthRouter from "./health";
import poisRouter from "./pois";
import audioRouter from "./audio";
import translationsRouter from "./translations";
import toursRouter from "./tours";
import historyRouter from "./history";
import analyticsRouter from "./analytics";
import languagesRouter from "./languages";

const router: IRouter = Router();

router.use(healthRouter);
router.use("/pois", poisRouter);
router.use("/audio", audioRouter);
router.use("/translations", translationsRouter);
router.use("/tours", toursRouter);
router.use("/history", historyRouter);
router.use("/analytics", analyticsRouter);
router.use("/languages", languagesRouter);

export default router;
