import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { api } from "@/lib/api";
import { useState } from "react";

const LANGUAGES = [
  { code: "vi", label: "Tiếng Việt", flag: "🇻🇳" },
  { code: "en", label: "English",    flag: "🇬🇧" },
  { code: "zh", label: "中文",        flag: "🇨🇳" },
  { code: "ko", label: "한국어",      flag: "🇰🇷" },
  { code: "ja", label: "日本語",      flag: "🇯🇵" },
  { code: "fr", label: "Français",   flag: "🇫🇷" },
];

interface Translation {
  id: number;
  poiId: number;
  languageCode: string;
  title: string | null;
  narrativeText: string | null;
  updatedAt: string | null;
}

export default function TranslationsPage() {
  const qc = useQueryClient();
  const [filterLang, setFilterLang] = useState("vi");
  const [editing, setEditing] = useState<Translation | null>(null);
  const [editText, setEditText] = useState("");

  const { data: pois = [] } = useQuery({ queryKey: ["pois"], queryFn: () => api.listPois() });
  const { data: translations = [], isLoading } = useQuery({
    queryKey: ["translations"],
    queryFn: async () => {
      const res = await fetch("/api/translations");
      if (!res.ok) return [];
      return res.json() as Promise<Translation[]>;
    },
  });

  const saveMut = useMutation({
    mutationFn: async ({ id, narrativeText }: { id: number; narrativeText: string }) => {
      const r = await fetch(`/api/translations/${id}`, {
        method: "PATCH",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ narrativeText }),
      });
      if (!r.ok) throw new Error("Lưu thất bại");
    },
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ["translations"] });
      setEditing(null);
    },
  });

  const byLang = translations.filter(t => t.languageCode === filterLang);
  const coverage: Record<string, number> = {};
  LANGUAGES.forEach(l => {
    coverage[l.code] = translations.filter(t => t.languageCode === l.code && t.narrativeText).length;
  });

  return (
    <div className="p-8 max-w-5xl">
      <div className="mb-6">
        <h1 className="text-2xl font-bold text-gray-900">🌐 Quản Lý Bản Dịch</h1>
        <p className="text-gray-500 text-sm mt-1">Nội dung thuyết minh đa ngôn ngữ cho từng điểm tham quan</p>
      </div>

      {/* Coverage stats */}
      <div className="grid grid-cols-6 gap-2 mb-6">
        {LANGUAGES.map(l => {
          const count = coverage[l.code] ?? 0;
          const pct = pois.length ? Math.round(count / pois.length * 100) : 0;
          return (
            <div key={l.code} className="bg-white border border-gray-100 rounded-2xl p-3 shadow-sm text-center">
              <p className="text-xl">{l.flag}</p>
              <p className="text-base font-bold text-gray-900 mt-0.5">{count}/{pois.length}</p>
              <p className="text-[10px] text-gray-400">{pct}%</p>
              <div className="w-full bg-gray-100 rounded-full h-1 mt-1">
                <div className="bg-orange-400 h-1 rounded-full transition-all" style={{ width: `${pct}%` }} />
              </div>
            </div>
          );
        })}
      </div>

      {/* Language filter */}
      <div className="flex gap-2 mb-5 flex-wrap">
        {LANGUAGES.map(l => (
          <button key={l.code} onClick={() => setFilterLang(l.code)}
            className={`px-3 py-1.5 rounded-full text-xs font-medium transition-colors ${filterLang === l.code ? "bg-orange-500 text-white" : "bg-gray-100 text-gray-600 hover:bg-orange-50"}`}>
            {l.flag} {l.label}
          </button>
        ))}
      </div>

      {/* Translation cards */}
      {isLoading ? (
        <div className="text-center py-16 text-gray-400">Đang tải...</div>
      ) : (
        <div className="space-y-3">
          {pois.map(poi => {
            const t = byLang.find(x => x.poiId === poi.id);
            const hasText = !!(t?.narrativeText);
            return (
              <div key={poi.id} className={`bg-white border rounded-2xl shadow-sm overflow-hidden ${hasText ? "border-gray-100" : "border-orange-200"}`}>
                <div className="flex items-center gap-3 px-5 py-3 border-b border-gray-50">
                  <div className={`w-2 h-2 rounded-full ${hasText ? "bg-green-400" : "bg-orange-300"}`} />
                  <p className="font-semibold text-gray-800 flex-1">{poi.name}</p>
                  <span className="text-xs text-gray-400">QR: {poi.qrCode}</span>
                  {!hasText && <span className="text-[11px] bg-orange-100 text-orange-600 px-2 py-0.5 rounded-full">Chưa có bản dịch</span>}
                </div>
                <div className="px-5 py-3">
                  {editing?.id === t?.id ? (
                    <div>
                      <p className="text-[10px] text-gray-400 mb-1.5">Nội dung thuyết minh ({LANGUAGES.find(l => l.code === filterLang)?.flag} {filterLang.toUpperCase()})</p>
                      <textarea
                        value={editText}
                        onChange={e => setEditText(e.target.value)}
                        rows={4}
                        className="w-full text-sm border border-gray-200 rounded-xl px-3 py-2 focus:outline-none focus:ring-2 focus:ring-orange-300 resize-none"
                      />
                      <div className="flex gap-2 mt-2">
                        <button onClick={() => editing && saveMut.mutate({ id: editing.id, narrativeText: editText })}
                          disabled={saveMut.isPending}
                          className="px-4 py-1.5 bg-orange-500 text-white text-xs rounded-lg hover:bg-orange-600 disabled:opacity-50">
                          {saveMut.isPending ? "Đang lưu..." : "💾 Lưu"}
                        </button>
                        <button onClick={() => setEditing(null)} className="px-3 py-1.5 bg-gray-100 text-gray-600 text-xs rounded-lg hover:bg-gray-200">Hủy</button>
                      </div>
                    </div>
                  ) : (
                    <div className="flex items-start gap-3">
                      <p className="flex-1 text-sm text-gray-700 leading-relaxed">
                        {t?.narrativeText ?? <span className="text-gray-300 italic">Chưa có nội dung thuyết minh</span>}
                      </p>
                      <button
                        onClick={() => {
                          if (t) { setEditing(t); setEditText(t.narrativeText ?? ""); }
                        }}
                        disabled={!t}
                        className="flex-shrink-0 text-xs px-2.5 py-1 bg-gray-50 text-gray-500 rounded-lg hover:bg-orange-50 hover:text-orange-600 disabled:opacity-30">
                        ✏️ Sửa
                      </button>
                    </div>
                  )}
                </div>
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
}
