import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { api } from "@/lib/api";

const LANG_LABELS: Record<string, string> = {
  vi: "🇻🇳 Tiếng Việt", en: "🇬🇧 English", zh: "🇨🇳 中文",
  ko: "🇰🇷 한국어", ja: "🇯🇵 日本語", fr: "🇫🇷 Français",
};

export default function AudioPage() {
  const qc = useQueryClient();
  const { data: pois = [] } = useQuery({ queryKey: ["pois"], queryFn: () => api.listPois() });
  const { data: audioFiles = [], isLoading } = useQuery({
    queryKey: ["audio-files"],
    queryFn: async () => {
      const res = await fetch("/api/audio");
      if (!res.ok) return [];
      return res.json() as Promise<Array<{ id: number; poiId: number; languageCode: string; fileUrl: string; durationSeconds: number | null; createdAt: string }>>;
    },
  });

  const deleteMut = useMutation({
    mutationFn: async (id: number) => {
      const r = await fetch(`/api/audio/${id}`, { method: "DELETE" });
      if (!r.ok) throw new Error("Xóa thất bại");
    },
    onSuccess: () => qc.invalidateQueries({ queryKey: ["audio-files"] }),
  });

  const testMut = useMutation({
    mutationFn: async ({ poiId, lang }: { poiId: number; lang: string }) => {
      const r = await fetch(`/api/audio/play?poiId=${poiId}&lang=${lang}`);
      if (!r.ok) throw new Error("Không có audio");
      const blob = await r.blob();
      const url = URL.createObjectURL(blob);
      const audio = new Audio(url);
      audio.play();
    },
  });

  const poiMap = Object.fromEntries(pois.map(p => [p.id, p.name]));

  const stats = {
    total: audioFiles.length,
    withDuration: audioFiles.filter(f => f.durationSeconds).length,
    langs: [...new Set(audioFiles.map(f => f.languageCode))].length,
  };

  return (
    <div className="p-8 max-w-5xl">
      <div className="mb-6">
        <h1 className="text-2xl font-bold text-gray-900">🔊 Quản Lý Audio</h1>
        <p className="text-gray-500 text-sm mt-1">File âm thanh thu sẵn · TTS on-the-fly qua Google Translate API</p>
      </div>

      {/* Stats */}
      <div className="grid grid-cols-3 gap-4 mb-6">
        {[
          { label: "File audio", val: stats.total, icon: "🎵" },
          { label: "Ngôn ngữ", val: stats.langs, icon: "🌐" },
          { label: "Có thời lượng", val: stats.withDuration, icon: "⏱" },
        ].map(s => (
          <div key={s.label} className="bg-white border border-gray-100 rounded-2xl p-4 shadow-sm">
            <div className="text-2xl mb-1">{s.icon}</div>
            <p className="text-2xl font-bold text-gray-900">{s.val}</p>
            <p className="text-gray-500 text-xs">{s.label}</p>
          </div>
        ))}
      </div>

      {/* How TTS works */}
      <div className="bg-blue-50 border border-blue-100 rounded-2xl px-5 py-4 mb-6 text-sm text-blue-800">
        <p className="font-semibold mb-1">📡 Luồng phát audio tự động</p>
        <p className="text-xs text-blue-700">
          1. App gọi <code className="bg-blue-100 px-1 rounded">/api/audio/play?poiId=&amp;lang=</code> →
          2. Backend kiểm tra bảng <code className="bg-blue-100 px-1 rounded">audio_files</code> →
          3. Nếu có file thu sẵn: trả về file →
          4. Nếu không: đọc <code className="bg-blue-100 px-1 rounded">translations.narrative_text</code> → sinh TTS qua Google Translate →
          5. App phát audio đúng ngôn ngữ
        </p>
      </div>

      {/* Audio file table */}
      <div className="bg-white border border-gray-100 rounded-2xl shadow-sm overflow-hidden mb-6">
        <div className="flex items-center justify-between px-5 py-3 border-b border-gray-50">
          <p className="font-semibold text-gray-800">File audio thu sẵn</p>
          <span className="text-xs text-gray-400">{audioFiles.length} file</span>
        </div>
        {isLoading ? (
          <div className="flex items-center justify-center h-32 text-gray-400">Đang tải...</div>
        ) : audioFiles.length === 0 ? (
          <div className="flex flex-col items-center justify-center h-32 text-gray-400">
            <span className="text-3xl mb-2">🎵</span>
            <p className="text-sm">Chưa có file audio nào</p>
            <p className="text-xs mt-1">Hệ thống sẽ tự sinh TTS khi người dùng nghe</p>
          </div>
        ) : (
          <table className="w-full text-sm">
            <thead className="bg-gray-50 text-xs text-gray-500 uppercase">
              <tr>
                <th className="px-4 py-2 text-left">POI</th>
                <th className="px-4 py-2 text-left">Ngôn ngữ</th>
                <th className="px-4 py-2 text-left">Thời lượng</th>
                <th className="px-4 py-2 text-left">File URL</th>
                <th className="px-4 py-2 text-right">Thao tác</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-50">
              {audioFiles.map(f => (
                <tr key={f.id} className="hover:bg-gray-50">
                  <td className="px-4 py-2.5 font-medium text-orange-700">{poiMap[f.poiId] ?? `POI #${f.poiId}`}</td>
                  <td className="px-4 py-2.5 text-gray-600">{LANG_LABELS[f.languageCode] ?? f.languageCode}</td>
                  <td className="px-4 py-2.5 text-gray-500">{f.durationSeconds ? `${f.durationSeconds}s` : "—"}</td>
                  <td className="px-4 py-2.5 text-gray-400 text-xs truncate max-w-[180px]">{f.fileUrl}</td>
                  <td className="px-4 py-2.5 text-right">
                    <div className="flex gap-1.5 justify-end">
                      <button onClick={() => testMut.mutate({ poiId: f.poiId, lang: f.languageCode })}
                        className="text-xs px-2 py-1 bg-blue-50 text-blue-600 rounded-lg hover:bg-blue-100">▶ Test</button>
                      <button onClick={() => { if (confirm("Xóa file này?")) deleteMut.mutate(f.id); }}
                        className="text-xs px-2 py-1 bg-red-50 text-red-500 rounded-lg hover:bg-red-100">🗑</button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>

      {/* TTS on-the-fly test panel */}
      <div className="bg-white border border-gray-100 rounded-2xl shadow-sm p-5">
        <p className="font-semibold text-gray-800 mb-3">🧪 Test TTS On-The-Fly</p>
        <p className="text-xs text-gray-500 mb-4">Chọn POI + ngôn ngữ → server sinh TTS từ bảng translations → phát thử</p>
        <div className="grid grid-cols-2 gap-3">
          {pois.map(p => (
            <div key={p.id} className="border border-gray-100 rounded-xl p-3">
              <p className="text-xs font-semibold text-gray-800 mb-2">{p.name}</p>
              <div className="flex flex-wrap gap-1.5">
                {Object.entries(LANG_LABELS).map(([code, label]) => (
                  <button key={code} onClick={() => testMut.mutate({ poiId: p.id, lang: code })}
                    disabled={testMut.isPending}
                    className="text-[10px] px-2 py-1 bg-orange-50 text-orange-700 rounded-lg hover:bg-orange-100 disabled:opacity-50">
                    {label.split(" ")[0]}
                  </button>
                ))}
              </div>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}
