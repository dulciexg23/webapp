import { pgTable, text, serial, integer, real, boolean, timestamp, varchar } from "drizzle-orm/pg-core";
import { createInsertSchema } from "drizzle-zod";
import { z } from "zod/v4";

// ─── Tours (Phố ẩm thực / Tour tham quan) ──────────────────────────────────
export const toursTable = pgTable("tours", {
  id: serial("id").primaryKey(),
  name: text("name").notNull(),
  description: text("description"),
  streetName: text("street_name").notNull(),
  isActive: boolean("is_active").notNull().default(true),
  createdAt: timestamp("created_at").notNull().defaultNow(),
  updatedAt: timestamp("updated_at").notNull().defaultNow(),
});

export const insertTourSchema = createInsertSchema(toursTable).omit({ id: true, createdAt: true, updatedAt: true });
export type InsertTour = z.infer<typeof insertTourSchema>;
export type Tour = typeof toursTable.$inferSelect;

// ─── POI (Điểm thuyết minh) ─────────────────────────────────────────────────
export const poisTable = pgTable("pois", {
  id: serial("id").primaryKey(),
  name: text("name").notNull(),
  description: text("description"),
  lat: real("lat").notNull(),
  lng: real("lng").notNull(),
  radius: real("radius").notNull().default(30),
  priority: integer("priority").notNull().default(5),
  qrCode: varchar("qr_code", { length: 100 }),
  tourId: integer("tour_id").references(() => toursTable.id, { onDelete: "set null" }),
  isActive: boolean("is_active").notNull().default(true),
  createdAt: timestamp("created_at").notNull().defaultNow(),
  updatedAt: timestamp("updated_at").notNull().defaultNow(),
});

export const insertPoiSchema = createInsertSchema(poisTable).omit({ id: true, createdAt: true, updatedAt: true });
export type InsertPoi = z.infer<typeof insertPoiSchema>;
export type Poi = typeof poisTable.$inferSelect;

// ─── Languages (Ngôn ngữ hỗ trợ) ────────────────────────────────────────────
export const languagesTable = pgTable("languages", {
  code: varchar("code", { length: 10 }).primaryKey(),
  name: text("name").notNull(),
  nativeName: text("native_name").notNull(),
  isActive: boolean("is_active").notNull().default(true),
});

export type Language = typeof languagesTable.$inferSelect;

// ─── Translations (Nội dung thuyết minh) ─────────────────────────────────────
export const translationsTable = pgTable("translations", {
  id: serial("id").primaryKey(),
  poiId: integer("poi_id").notNull().references(() => poisTable.id, { onDelete: "cascade" }),
  languageCode: varchar("language_code", { length: 10 }).notNull().references(() => languagesTable.code),
  title: text("title"),
  narrativeText: text("narrative_text").notNull(),
  createdAt: timestamp("created_at").notNull().defaultNow(),
  updatedAt: timestamp("updated_at").notNull().defaultNow(),
});

export const insertTranslationSchema = createInsertSchema(translationsTable).omit({ id: true, createdAt: true, updatedAt: true });
export type InsertTranslation = z.infer<typeof insertTranslationSchema>;
export type Translation = typeof translationsTable.$inferSelect;

// ─── Audio Files (File âm thanh thu sẵn) ─────────────────────────────────────
export const audioFilesTable = pgTable("audio_files", {
  id: serial("id").primaryKey(),
  poiId: integer("poi_id").notNull().references(() => poisTable.id, { onDelete: "cascade" }),
  languageCode: varchar("language_code", { length: 10 }).notNull().references(() => languagesTable.code),
  fileUrl: text("file_url").notNull(),
  durationSeconds: integer("duration_seconds"),
  fileSize: integer("file_size"),
  createdAt: timestamp("created_at").notNull().defaultNow(),
});

export const insertAudioFileSchema = createInsertSchema(audioFilesTable).omit({ id: true, createdAt: true });
export type InsertAudioFile = z.infer<typeof insertAudioFileSchema>;
export type AudioFile = typeof audioFilesTable.$inferSelect;

// ─── History (Lịch sử nghe thuyết minh) ──────────────────────────────────────
export const historyTable = pgTable("history", {
  id: serial("id").primaryKey(),
  poiId: integer("poi_id").notNull().references(() => poisTable.id, { onDelete: "cascade" }),
  languageCode: varchar("language_code", { length: 10 }).notNull(),
  triggerType: varchar("trigger_type", { length: 20 }).notNull(), // gps | qr | manual
  listenDurationSeconds: integer("listen_duration_seconds"),
  sessionId: varchar("session_id", { length: 100 }),
  createdAt: timestamp("created_at").notNull().defaultNow(),
});

export const insertHistorySchema = createInsertSchema(historyTable).omit({ id: true, createdAt: true });
export type InsertHistory = z.infer<typeof insertHistorySchema>;
export type History = typeof historyTable.$inferSelect;
