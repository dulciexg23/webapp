const BASE_URL = "/api";

async function fetchJson<T>(path: string, options?: RequestInit): Promise<T> {
  const res = await fetch(`${BASE_URL}${path}`, {
    headers: { "Content-Type": "application/json", ...options?.headers },
    ...options,
  });
  if (!res.ok) {
    const err = await res.text().catch(() => res.statusText);
    throw new Error(err || `HTTP ${res.status}`);
  }
  if (res.status === 204) return undefined as T;
  return res.json();
}

export interface Poi {
  id: number;
  name: string;
  description?: string;
  lat: number;
  lng: number;
  radius: number;
  priority: number;
  qrCode?: string;
  tourId?: number;
  isActive: boolean;
  createdAt: string;
}

export interface PoiDetail extends Poi {
  translations: Translation[];
  audioFiles: AudioFile[];
}

export interface Translation {
  id: number;
  poiId: number;
  languageCode: string;
  title?: string;
  narrativeText: string;
  createdAt: string;
}

export interface AudioFile {
  id: number;
  poiId: number;
  languageCode: string;
  fileUrl: string;
  durationSeconds?: number;
  fileSize?: number;
  createdAt: string;
}

export interface Tour {
  id: number;
  name: string;
  description?: string;
  streetName: string;
  isActive: boolean;
  totalPois: number;
  createdAt: string;
}

export interface TourDetail extends Tour {
  pois: Poi[];
}

export interface Language {
  code: string;
  name: string;
  nativeName: string;
  isActive: boolean;
}

export interface PoiStat {
  poiId: number;
  poiName: string;
  totalPlays: number;
  avgListenDuration?: number;
}

export interface AnalyticsSummary {
  totalPois: number;
  totalPlays: number;
  totalTours: number;
  totalAudioFiles: number;
  topLanguage?: string;
  avgListenDuration: number;
  totalPlaysToday: number;
  gpsPlays: number;
  qrPlays: number;
  manualPlays: number;
  poisWithAudio: number;
  audioCoverageRate: number;
}

export interface AnalyticsBreakdownItem {
  key: string;
  label: string;
  total: number;
}

export interface AnalyticsTrendPoint {
  date: string;
  label: string;
  totalPlays: number;
}

export interface AudioCoverageStat {
  languageCode: string;
  label: string;
  totalFiles: number;
  uniquePois: number;
}

export interface HistoryItem {
  id: number;
  poiId: number;
  name?: string;
  languageCode: string;
  triggerType: string;
  listenDurationSeconds?: number;
  sessionId?: string;
  deviceId?: string;
  createdAt: string;
}

export interface AnalyticsOverview {
  summary: AnalyticsSummary;
  playsByDay: AnalyticsTrendPoint[];
  triggerBreakdown: AnalyticsBreakdownItem[];
  languageBreakdown: AnalyticsBreakdownItem[];
  audioCoverage: AudioCoverageStat[];
  topPois: PoiStat[];
  recentHistory: HistoryItem[];
}

export const api = {
  listTours: () => fetchJson<Tour[]>("/tours"),
  getTour: (id: number) => fetchJson<TourDetail>(`/tours/${id}`),
  createTour: (data: Partial<Tour>) =>
    fetchJson<Tour>("/tours", { method: "POST", body: JSON.stringify(data) }),
  updateTour: (id: number, data: Partial<Tour>) =>
    fetchJson<Tour>(`/tours/${id}`, { method: "PUT", body: JSON.stringify(data) }),
  deleteTour: (id: number) => fetchJson<void>(`/tours/${id}`, { method: "DELETE" }),

  listPois: (tourId?: number) =>
    fetchJson<Poi[]>(`/pois${tourId ? `?tourId=${tourId}` : ""}`),
  getPoi: (id: number) => fetchJson<PoiDetail>(`/pois/${id}`),
  createPoi: (data: Partial<Poi>) =>
    fetchJson<Poi>("/pois", { method: "POST", body: JSON.stringify(data) }),
  updatePoi: (id: number, data: Partial<Poi>) =>
    fetchJson<Poi>(`/pois/${id}`, { method: "PUT", body: JSON.stringify(data) }),
  deletePoi: (id: number) => fetchJson<void>(`/pois/${id}`, { method: "DELETE" }),

  listTranslations: (poiId: number) =>
    fetchJson<Translation[]>(`/translations?poiId=${poiId}`),
  createTranslation: (data: Partial<Translation>) =>
    fetchJson<Translation>("/translations", { method: "POST", body: JSON.stringify(data) }),
  updateTranslation: (id: number, data: Partial<Translation>) =>
    fetchJson<Translation>(`/translations/${id}`, { method: "PUT", body: JSON.stringify(data) }),
  deleteTranslation: (id: number) =>
    fetchJson<void>(`/translations/${id}`, { method: "DELETE" }),

  listAudio: (poiId?: number, languageCode?: string) => {
    const params = new URLSearchParams();
    if (poiId) params.set("poiId", String(poiId));
    if (languageCode) params.set("languageCode", languageCode);
    return fetchJson<AudioFile[]>(`/audio${params.size ? `?${params}` : ""}`);
  },
  createAudio: (data: Partial<AudioFile>) =>
    fetchJson<AudioFile>("/audio", { method: "POST", body: JSON.stringify(data) }),
  deleteAudio: (id: number) => fetchJson<void>(`/audio/${id}`, { method: "DELETE" }),

  listLanguages: () => fetchJson<Language[]>("/languages"),

  getTopPois: (limit?: number) =>
    fetchJson<PoiStat[]>(`/analytics/top-pois${limit ? `?limit=${limit}` : ""}`),
  getSummary: () => fetchJson<AnalyticsSummary>("/analytics/summary"),
  getOverview: (days?: number, topLimit?: number) => {
    const params = new URLSearchParams();
    if (days) params.set("days", String(days));
    if (topLimit) params.set("topLimit", String(topLimit));
    return fetchJson<AnalyticsOverview>(`/analytics/overview${params.size ? `?${params}` : ""}`);
  },
  listHistory: (limit = 50) => fetchJson<HistoryItem[]>(`/history?limit=${limit}`),
};
