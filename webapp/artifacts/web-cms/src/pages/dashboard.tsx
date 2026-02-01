import { useQuery } from "@tanstack/react-query";
import type { ElementType } from "react";
import { Area, AreaChart, Bar, BarChart, Cell, Pie, PieChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import { AudioLines, MapPin, PlayCircle, Radar } from "lucide-react";
import { api } from "@/lib/api";
import { Badge } from "@/components/ui/badge";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";

const TRIGGER_COLORS = ["#f97316", "#2563eb", "#14b8a6", "#8b5cf6"];
const LANGUAGE_COLORS = ["#fb7185", "#f59e0b", "#10b981", "#3b82f6", "#8b5cf6", "#ec4899"];

export default function DashboardPage() {
  const { data, isLoading } = useQuery({
    queryKey: ["analytics-overview"],
    queryFn: () => api.getOverview(7, 6),
  });

  const summary = data?.summary;

  return (
    <div className="space-y-8">
      <section className="rounded-[28px] border border-orange-100 bg-[radial-gradient(circle_at_top,_rgba(251,146,60,0.22),_transparent_38%),linear-gradient(180deg,_#fff7ed_0%,_#ffffff_55%,_#f8fafc_100%)] p-6 shadow-[0_20px_50px_rgba(15,23,42,0.08)]">
        <div className="flex flex-col gap-4 lg:flex-row lg:items-end lg:justify-between">
          <div>
            <p className="text-xs font-semibold uppercase tracking-[0.3em] text-orange-500">Analytics Overview</p>
            <h1 className="mt-3 font-serif text-4xl font-bold text-slate-950">Toan canh audio tour Vinh Khanh</h1>
            <p className="mt-2 max-w-2xl text-sm text-slate-600">
              Tong hop su dung GPS, QR, audio thu san va lich su nghe de doi chieu nhanh xem app dang van hanh co dung y tuong du an hay khong.
            </p>
          </div>
          <div className="grid grid-cols-2 gap-3 sm:grid-cols-4">
            <MiniHighlight label="Top language" value={summary?.topLanguage?.toUpperCase() ?? "-"} loading={isLoading} />
            <MiniHighlight label="GPS plays" value={summary?.gpsPlays} loading={isLoading} />
            <MiniHighlight label="QR plays" value={summary?.qrPlays} loading={isLoading} />
            <MiniHighlight label="Manual" value={summary?.manualPlays} loading={isLoading} />
          </div>
        </div>
      </section>

      <section className="grid grid-cols-1 gap-5 md:grid-cols-2 xl:grid-cols-4">
        <StatCard title="Tong POI" value={summary?.totalPois} icon={MapPin} loading={isLoading} tone="orange" />
        <StatCard title="Tong luot nghe" value={summary?.totalPlays} icon={PlayCircle} loading={isLoading} tone="blue" />
        <StatCard title="Luot nghe hom nay" value={summary?.totalPlaysToday} icon={Radar} loading={isLoading} tone="emerald" />
        <StatCard title="Do phu audio thu san" value={summary ? `${summary.audioCoverageRate}%` : undefined} icon={AudioLines} loading={isLoading} tone="rose" />
      </section>

      <section className="grid grid-cols-1 gap-6 xl:grid-cols-[1.35fr_0.95fr]">
        <Card className="border-slate-200/80 shadow-sm">
          <CardHeader>
            <CardTitle className="font-serif text-xl">Xu huong luot nghe 7 ngay</CardTitle>
          </CardHeader>
          <CardContent className="h-[300px]">
            {isLoading ? <Skeleton className="h-full w-full rounded-2xl" /> : <PlaysTrendChart data={data?.playsByDay ?? []} />}
          </CardContent>
        </Card>

        <Card className="border-slate-200/80 shadow-sm">
          <CardHeader>
            <CardTitle className="font-serif text-xl">Ty le trigger GPS / QR / thu cong</CardTitle>
          </CardHeader>
          <CardContent className="grid h-[300px] grid-cols-1 gap-4 md:grid-cols-[1fr_180px]">
            {isLoading ? <Skeleton className="h-full w-full rounded-2xl" /> : <TriggerPieChart data={data?.triggerBreakdown ?? []} />}
            <div className="space-y-3">
              {(data?.triggerBreakdown ?? []).map((item, index) => (
                <div key={item.key} className="rounded-2xl border border-slate-200 bg-slate-50/80 p-3">
                  <div className="flex items-center gap-2 text-sm font-semibold text-slate-900">
                    <span className="h-3 w-3 rounded-full" style={{ backgroundColor: TRIGGER_COLORS[index % TRIGGER_COLORS.length] }} />
                    {item.label}
                  </div>
                  <p className="mt-2 text-2xl font-bold text-slate-950">{item.total}</p>
                </div>
              ))}
            </div>
          </CardContent>
        </Card>
      </section>

      <section className="grid grid-cols-1 gap-6 xl:grid-cols-[1fr_1fr]">
        <Card className="border-slate-200/80 shadow-sm">
          <CardHeader>
            <CardTitle className="font-serif text-xl">Ngon ngu duoc nghe nhieu</CardTitle>
          </CardHeader>
          <CardContent className="h-[320px]">
            {isLoading ? <Skeleton className="h-full w-full rounded-2xl" /> : <LanguageBarChart data={data?.languageBreakdown ?? []} />}
          </CardContent>
        </Card>

        <Card className="border-slate-200/80 shadow-sm">
          <CardHeader>
            <CardTitle className="font-serif text-xl">Do phu audio thu san</CardTitle>
          </CardHeader>
          <CardContent className="space-y-3">
            {isLoading ? (
              <>
                <Skeleton className="h-16 w-full rounded-2xl" />
                <Skeleton className="h-16 w-full rounded-2xl" />
                <Skeleton className="h-16 w-full rounded-2xl" />
              </>
            ) : (
              (data?.audioCoverage ?? []).map((item, index) => (
                <div key={item.languageCode} className="rounded-2xl border border-slate-200 bg-white p-4 shadow-sm">
                  <div className="flex items-center justify-between gap-4">
                    <div>
                      <p className="text-sm font-semibold text-slate-950">{item.label}</p>
                      <p className="text-xs text-slate-500">{item.uniquePois} POI co audio thu san</p>
                    </div>
                    <Badge variant="secondary" className="rounded-full bg-slate-100 text-slate-700">
                      {item.totalFiles} file
                    </Badge>
                  </div>
                  <div className="mt-3 h-2 overflow-hidden rounded-full bg-slate-100">
                    <div
                      className="h-full rounded-full"
                      style={{
                        width: `${Math.min(100, (item.uniquePois / Math.max(summary?.totalPois ?? 1, 1)) * 100)}%`,
                        backgroundColor: LANGUAGE_COLORS[index % LANGUAGE_COLORS.length],
                      }}
                    />
                  </div>
                </div>
              ))
            )}
          </CardContent>
        </Card>
      </section>

      <section className="grid grid-cols-1 gap-6 xl:grid-cols-[1.15fr_0.85fr]">
        <Card className="border-slate-200/80 shadow-sm">
          <CardHeader>
            <CardTitle className="font-serif text-xl">Top POI duoc nghe nhieu nhat</CardTitle>
          </CardHeader>
          <CardContent>
            {isLoading ? (
              <div className="space-y-2">
                {[...Array(6)].map((_, i) => <Skeleton key={i} className="h-12 w-full" />)}
              </div>
            ) : (
              <div className="rounded-2xl border border-slate-200">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>POI</TableHead>
                      <TableHead className="text-right">Luot nghe</TableHead>
                      <TableHead className="text-right">Nghe TB</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {data?.topPois.map((poi) => (
                      <TableRow key={poi.poiId}>
                        <TableCell className="font-medium text-slate-900">{poi.poiName}</TableCell>
                        <TableCell className="text-right">
                          <Badge variant="secondary">{poi.totalPlays}</Badge>
                        </TableCell>
                        <TableCell className="text-right text-slate-500">
                          {poi.avgListenDuration ? `${Math.round(poi.avgListenDuration)}s` : "-"}
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </div>
            )}
          </CardContent>
        </Card>

        <Card className="border-slate-200/80 shadow-sm">
          <CardHeader>
            <CardTitle className="font-serif text-xl">Lich su gan day</CardTitle>
          </CardHeader>
          <CardContent className="space-y-3">
            {isLoading ? (
              <>
                <Skeleton className="h-16 w-full rounded-2xl" />
                <Skeleton className="h-16 w-full rounded-2xl" />
                <Skeleton className="h-16 w-full rounded-2xl" />
              </>
            ) : (
              (data?.recentHistory ?? []).map((item) => (
                <div key={item.id} className="rounded-2xl border border-slate-200 bg-slate-50/80 p-4">
                  <div className="flex items-start justify-between gap-3">
                    <div>
                      <p className="font-semibold text-slate-950">{item.name ?? `POI #${item.poiId}`}</p>
                      <p className="mt-1 text-xs text-slate-500">{new Date(item.createdAt).toLocaleString("vi-VN")}</p>
                    </div>
                    <Badge variant="outline" className="rounded-full uppercase">{item.triggerType}</Badge>
                  </div>
                  <div className="mt-3 flex items-center gap-3 text-xs text-slate-600">
                    <span>{item.languageCode.toUpperCase()}</span>
                    <span>{item.listenDurationSeconds ? `${item.listenDurationSeconds}s` : "duration n/a"}</span>
                  </div>
                </div>
              ))
            )}
          </CardContent>
        </Card>
      </section>
    </div>
  );
}

function MiniHighlight({ label, value, loading }: { label: string; value?: string | number; loading: boolean }) {
  return (
    <div className="rounded-2xl border border-white/70 bg-white/70 px-4 py-3 shadow-sm backdrop-blur">
      <p className="text-[11px] uppercase tracking-[0.18em] text-slate-500">{label}</p>
      {loading ? <Skeleton className="mt-2 h-6 w-16" /> : <p className="mt-2 text-lg font-bold text-slate-950">{value ?? "-"}</p>}
    </div>
  );
}

function StatCard({
  title,
  value,
  icon: Icon,
  loading,
  tone,
}: {
  title: string;
  value?: string | number;
  icon: ElementType;
  loading: boolean;
  tone: "orange" | "blue" | "emerald" | "rose";
}) {
  const toneStyles = {
    orange: "from-orange-50 to-white text-orange-500",
    blue: "from-blue-50 to-white text-blue-500",
    emerald: "from-emerald-50 to-white text-emerald-500",
    rose: "from-rose-50 to-white text-rose-500",
  } as const;

  return (
    <Card className={`border-slate-200 bg-gradient-to-br ${toneStyles[tone]} shadow-sm`}>
      <CardHeader className="flex flex-row items-center justify-between pb-2">
        <CardTitle className="text-sm font-medium text-slate-500">{title}</CardTitle>
        <Icon className="h-5 w-5" />
      </CardHeader>
      <CardContent>
        {loading ? <Skeleton className="h-8 w-24" /> : <div className="text-3xl font-bold text-slate-950">{value ?? "-"}</div>}
      </CardContent>
    </Card>
  );
}

function PlaysTrendChart({ data }: { data: Array<{ label: string; totalPlays: number }> }) {
  return (
    <ResponsiveContainer width="100%" height="100%">
      <AreaChart data={data}>
        <defs>
          <linearGradient id="playsFill" x1="0" y1="0" x2="0" y2="1">
            <stop offset="5%" stopColor="#f97316" stopOpacity={0.35} />
            <stop offset="95%" stopColor="#f97316" stopOpacity={0.02} />
          </linearGradient>
        </defs>
        <XAxis dataKey="label" tickLine={false} axisLine={false} tick={{ fill: "#64748b", fontSize: 12 }} />
        <YAxis allowDecimals={false} tickLine={false} axisLine={false} tick={{ fill: "#64748b", fontSize: 12 }} />
        <Tooltip />
        <Area type="monotone" dataKey="totalPlays" stroke="#f97316" strokeWidth={3} fill="url(#playsFill)" />
      </AreaChart>
    </ResponsiveContainer>
  );
}

function TriggerPieChart({ data }: { data: Array<{ label: string; total: number }> }) {
  return (
    <ResponsiveContainer width="100%" height="100%">
      <PieChart>
        <Tooltip />
        <Pie data={data} dataKey="total" nameKey="label" innerRadius={70} outerRadius={110} paddingAngle={4}>
          {data.map((item, index) => (
            <Cell key={item.label} fill={TRIGGER_COLORS[index % TRIGGER_COLORS.length]} />
          ))}
        </Pie>
      </PieChart>
    </ResponsiveContainer>
  );
}

function LanguageBarChart({ data }: { data: Array<{ label: string; total: number }> }) {
  return (
    <ResponsiveContainer width="100%" height="100%">
      <BarChart data={data} layout="vertical" margin={{ left: 20 }}>
        <XAxis type="number" allowDecimals={false} tickLine={false} axisLine={false} tick={{ fill: "#64748b", fontSize: 12 }} />
        <YAxis type="category" dataKey="label" tickLine={false} axisLine={false} width={110} tick={{ fill: "#334155", fontSize: 12 }} />
        <Tooltip />
        <Bar dataKey="total" radius={[0, 12, 12, 0]}>
          {data.map((item, index) => (
            <Cell key={item.label} fill={LANGUAGE_COLORS[index % LANGUAGE_COLORS.length]} />
          ))}
        </Bar>
      </BarChart>
    </ResponsiveContainer>
  );
}
