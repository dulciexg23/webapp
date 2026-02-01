import { useQuery } from "@tanstack/react-query";
import type { ElementType } from "react";
import { Bar, BarChart, Cell, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import { Clock3, ScanLine, ShieldCheck } from "lucide-react";
import { api } from "@/lib/api";
import { Badge } from "@/components/ui/badge";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";

const COLORS = ["#f97316", "#2563eb", "#10b981", "#8b5cf6", "#ec4899", "#f59e0b"];

export default function HistoryPage() {
  const { data: overview, isLoading: loadingOverview } = useQuery({
    queryKey: ["analytics-overview", "history"],
    queryFn: () => api.getOverview(14, 8),
  });

  const { data: history = [], isLoading: loadingHistory } = useQuery({
    queryKey: ["history", 100],
    queryFn: () => api.listHistory(100),
  });

  return (
    <div className="space-y-6">
      <div className="flex flex-col gap-3 md:flex-row md:items-end md:justify-between">
        <div>
          <h1 className="font-serif text-3xl font-bold text-slate-950">Lich su va chong trung lap</h1>
          <p className="mt-1 text-sm text-slate-500">
            Theo doi su kien nghe gan day, doi chieu trigger GPS / QR / thu cong va kiem tra xem lop dedupe dang giu analytics sach den muc nao.
          </p>
        </div>
        <div className="flex gap-3">
          <QuickPill icon={ShieldCheck} label="Dedupe window" value="90s server" />
          <QuickPill icon={ScanLine} label="QR path" value={`${overview?.summary.qrPlays ?? 0} plays`} />
          <QuickPill icon={Clock3} label="Avg listen" value={`${overview?.summary.avgListenDuration ?? 0}s`} />
        </div>
      </div>

      <div className="grid grid-cols-1 gap-6 xl:grid-cols-[0.95fr_1.05fr]">
        <Card className="border-slate-200/80 shadow-sm">
          <CardHeader>
            <CardTitle className="font-serif text-xl">Ngon ngu duoc dung trong lich su</CardTitle>
            <CardDescription>Neu mot ngon ngu tang bat thuong, rat de do la do geofence / QR / data seed.</CardDescription>
          </CardHeader>
          <CardContent className="h-[320px]">
            {loadingOverview ? <Skeleton className="h-full w-full rounded-2xl" /> : <LanguageBreakdownChart data={overview?.languageBreakdown ?? []} />}
          </CardContent>
        </Card>

        <Card className="border-slate-200/80 shadow-sm">
          <CardHeader>
            <CardTitle className="font-serif text-xl">Top POI theo lich su thuc te</CardTitle>
            <CardDescription>Bang xep hang nay phan anh du lieu da qua lop chong trung lap, nen dung de demo analytics on dinh hon.</CardDescription>
          </CardHeader>
          <CardContent>
            {loadingOverview ? (
              <div className="space-y-2">
                {[...Array(6)].map((_, i) => <Skeleton key={i} className="h-12 w-full" />)}
              </div>
            ) : (
              <div className="rounded-2xl border border-slate-200">
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>Hang</TableHead>
                      <TableHead>POI</TableHead>
                      <TableHead className="text-right">Tong luot nghe</TableHead>
                      <TableHead className="text-right">TB</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {(overview?.topPois ?? []).map((poi, index) => (
                      <TableRow key={poi.poiId}>
                        <TableCell className="text-slate-500">#{index + 1}</TableCell>
                        <TableCell className="font-medium text-slate-950">{poi.poiName}</TableCell>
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
      </div>

      <Card className="border-slate-200/80 shadow-sm">
        <CardHeader>
          <CardTitle className="font-serif text-xl">100 su kien gan nhat</CardTitle>
          <CardDescription>
            Day la du lieu de check tay xem event co bi lap nhieu qua hay khong khi test GPS, background, QR va offline sync.
          </CardDescription>
        </CardHeader>
        <CardContent>
          {loadingHistory ? (
            <div className="space-y-2">
              {[...Array(8)].map((_, i) => <Skeleton key={i} className="h-12 w-full" />)}
            </div>
          ) : (
            <div className="rounded-2xl border border-slate-200">
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>Thoi gian</TableHead>
                    <TableHead>POI</TableHead>
                    <TableHead>Trigger</TableHead>
                    <TableHead>Ngon ngu</TableHead>
                    <TableHead className="text-right">Duration</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {history.map((item) => (
                    <TableRow key={item.id}>
                      <TableCell className="text-slate-500">{new Date(item.createdAt).toLocaleString("vi-VN")}</TableCell>
                      <TableCell className="font-medium text-slate-950">{item.name ?? `POI #${item.poiId}`}</TableCell>
                      <TableCell>
                        <Badge variant="outline" className="rounded-full uppercase">{item.triggerType}</Badge>
                      </TableCell>
                      <TableCell>{item.languageCode.toUpperCase()}</TableCell>
                      <TableCell className="text-right text-slate-500">{item.listenDurationSeconds ? `${item.listenDurationSeconds}s` : "-"}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </div>
          )}
        </CardContent>
      </Card>
    </div>
  );
}

function QuickPill({ icon: Icon, label, value }: { icon: ElementType; label: string; value: string }) {
  return (
    <div className="rounded-2xl border border-slate-200 bg-white px-4 py-3 shadow-sm">
      <div className="flex items-center gap-2 text-xs uppercase tracking-[0.18em] text-slate-500">
        <Icon className="h-3.5 w-3.5" />
        {label}
      </div>
      <p className="mt-2 text-sm font-semibold text-slate-950">{value}</p>
    </div>
  );
}

function LanguageBreakdownChart({ data }: { data: Array<{ label: string; total: number }> }) {
  return (
    <ResponsiveContainer width="100%" height="100%">
      <BarChart data={data} layout="vertical" margin={{ left: 20 }}>
        <XAxis type="number" allowDecimals={false} tickLine={false} axisLine={false} tick={{ fill: "#64748b", fontSize: 12 }} />
        <YAxis type="category" dataKey="label" width={120} tickLine={false} axisLine={false} tick={{ fill: "#334155", fontSize: 12 }} />
        <Tooltip />
        <Bar dataKey="total" radius={[0, 12, 12, 0]}>
          {data.map((item, index) => (
            <Cell key={item.label} fill={COLORS[index % COLORS.length]} />
          ))}
        </Bar>
      </BarChart>
    </ResponsiveContainer>
  );
}
