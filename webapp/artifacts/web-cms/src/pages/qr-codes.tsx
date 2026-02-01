import { useEffect, useRef, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import QRCode from "qrcode";
import { Download, Printer, QrCode, CheckCircle, AlertCircle } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";

interface Poi {
  id: number;
  name: string;
  description: string;
  lat: number;
  lng: number;
  radius: number;
  qrCode: string | null;
}

interface QrCardProps {
  poi: Poi;
  baseUrl: string;
}

function QrCard({ poi, baseUrl }: QrCardProps) {
  const canvasRef = useRef<HTMLCanvasElement>(null);
  const [status, setStatus] = useState<"loading" | "ok" | "error">("loading");
  const [verified, setVerified] = useState(false);

  const qrValue = poi.qrCode ?? `QR-POI-${String(poi.id).padStart(3, "0")}`;

  useEffect(() => {
    if (!canvasRef.current) return;
    QRCode.toCanvas(canvasRef.current, qrValue, {
      width: 220,
      margin: 2,
      color: { dark: "#1a1a1a", light: "#ffffff" },
      errorCorrectionLevel: "H",
    })
      .then(() => setStatus("ok"))
      .catch(() => setStatus("error"));
  }, [qrValue]);

  // Verify QR → backend lookup
  async function verifyQr() {
    try {
      const res = await fetch(`/api/pois/qr/${encodeURIComponent(qrValue)}`);
      setVerified(res.ok);
    } catch {
      setVerified(false);
    }
  }

  function downloadPng() {
    const canvas = canvasRef.current;
    if (!canvas) return;

    // Vẽ canvas mới có label bên dưới
    const pad = 20;
    const labelH = 60;
    const out = document.createElement("canvas");
    out.width = canvas.width + pad * 2;
    out.height = canvas.height + pad * 2 + labelH;
    const ctx = out.getContext("2d")!;
    ctx.fillStyle = "#ffffff";
    ctx.fillRect(0, 0, out.width, out.height);
    ctx.drawImage(canvas, pad, pad);
    ctx.fillStyle = "#1a1a1a";
    ctx.font = "bold 14px sans-serif";
    ctx.textAlign = "center";
    ctx.fillText(poi.name, out.width / 2, canvas.height + pad + 24);
    ctx.font = "12px monospace";
    ctx.fillStyle = "#666";
    ctx.fillText(qrValue, out.width / 2, canvas.height + pad + 44);

    const a = document.createElement("a");
    a.download = `${qrValue}.png`;
    a.href = out.toDataURL("image/png");
    a.click();
  }

  return (
    <div className="bg-white border border-gray-200 rounded-2xl p-5 flex flex-col items-center gap-3 shadow-sm hover:shadow-md transition-shadow print:shadow-none print:border print:break-inside-avoid">
      {/* Header */}
      <div className="w-full flex items-center justify-between">
        <Badge variant="secondary" className="text-[10px] font-mono">{qrValue}</Badge>
        {status === "ok" ? (
          <span className="flex items-center gap-1 text-[10px] text-green-600">
            <CheckCircle className="w-3 h-3" /> Sẵn sàng
          </span>
        ) : status === "error" ? (
          <span className="flex items-center gap-1 text-[10px] text-red-500">
            <AlertCircle className="w-3 h-3" /> Lỗi
          </span>
        ) : (
          <span className="text-[10px] text-gray-400">Đang tạo…</span>
        )}
      </div>

      {/* QR Canvas */}
      <div className="bg-white p-2 rounded-xl border border-gray-100">
        <canvas ref={canvasRef} className="block rounded" />
      </div>

      {/* POI info */}
      <div className="text-center">
        <p className="font-semibold text-sm text-gray-800">{poi.name}</p>
        <p className="text-[11px] text-gray-500 mt-0.5">
          📍 {poi.lat.toFixed(4)}, {poi.lng.toFixed(4)} · Bán kính {poi.radius}m
        </p>
      </div>

      {/* Actions */}
      <div className="flex gap-2 w-full print:hidden">
        <Button
          size="sm"
          variant="outline"
          className="flex-1 text-xs h-8"
          onClick={downloadPng}
          disabled={status !== "ok"}
        >
          <Download className="w-3 h-3 mr-1" /> Tải PNG
        </Button>
        <Button
          size="sm"
          variant={verified ? "default" : "outline"}
          className={`flex-1 text-xs h-8 ${verified ? "bg-green-600 hover:bg-green-700" : ""}`}
          onClick={verifyQr}
          disabled={status !== "ok"}
        >
          {verified ? (
            <><CheckCircle className="w-3 h-3 mr-1" /> OK</>
          ) : (
            <><QrCode className="w-3 h-3 mr-1" /> Kiểm tra</>
          )}
        </Button>
      </div>
    </div>
  );
}

export default function QrCodesPage() {
  const { data: pois = [], isLoading, isError } = useQuery<Poi[]>({
    queryKey: ["/api/pois"],
    queryFn: async () => {
      const res = await fetch("/api/pois");
      if (!res.ok) throw new Error("Lỗi tải POIs");
      return res.json();
    },
  });

  const baseUrl = window.location.origin;

  function printAll() {
    window.print();
  }

  async function downloadAll() {
    for (const poi of pois) {
      const qrValue = poi.qrCode ?? `QR-POI-${String(poi.id).padStart(3, "0")}`;
      const canvas = document.createElement("canvas");
      await QRCode.toCanvas(canvas, qrValue, {
        width: 300, margin: 2, errorCorrectionLevel: "H",
      });
      const a = document.createElement("a");
      a.download = `${qrValue}.png`;
      a.href = canvas.toDataURL("image/png");
      a.click();
      await new Promise(r => setTimeout(r, 300));
    }
  }

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4 print:hidden">
        <div>
          <h1 className="text-2xl font-bold text-foreground flex items-center gap-2">
            <QrCode className="w-6 h-6 text-orange-500" />
            Mã QR Điểm Tham Quan
          </h1>
          <p className="text-sm text-muted-foreground mt-1">
            Tự động sinh QR code cho từng POI · Quét bằng app → tự động phát thuyết minh
          </p>
        </div>
        <div className="flex gap-2 print:hidden">
          <Button variant="outline" onClick={downloadAll} disabled={isLoading || pois.length === 0}>
            <Download className="w-4 h-4 mr-2" /> Tải tất cả PNG
          </Button>
          <Button onClick={printAll} disabled={isLoading || pois.length === 0}
            className="bg-orange-600 hover:bg-orange-700 text-white">
            <Printer className="w-4 h-4 mr-2" /> In tất cả
          </Button>
        </div>
      </div>

      {/* Info banner */}
      <div className="bg-orange-50 border border-orange-200 rounded-xl p-4 flex gap-3 print:hidden">
        <span className="text-2xl">📱</span>
        <div>
          <p className="text-sm font-semibold text-orange-800">Cách hoạt động</p>
          <p className="text-xs text-orange-700 mt-0.5">
            Dán QR code tại điểm tham quan tương ứng · Khi khách quét bằng app Vĩnh Khánh Tour
            → app nhận mã → gọi API → tự động phát thuyết minh đúng ngôn ngữ đang chọn.
            Nội dung QR = mã định danh POI (ví dụ <code className="bg-orange-100 px-1 rounded">QR-POI-001</code>).
          </p>
        </div>
      </div>

      {/* Loading / Error */}
      {isLoading && (
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4 gap-5">
          {[1, 2, 3, 4].map(i => (
            <div key={i} className="bg-gray-100 animate-pulse rounded-2xl h-72" />
          ))}
        </div>
      )}

      {isError && (
        <div className="text-center py-16 text-red-500">
          <AlertCircle className="w-10 h-10 mx-auto mb-2" />
          <p>Không thể tải danh sách POI. Kiểm tra backend.</p>
        </div>
      )}

      {/* QR Grid */}
      {!isLoading && !isError && (
        <>
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4 gap-5">
            {pois.map(poi => (
              <QrCard key={poi.id} poi={poi} baseUrl={baseUrl} />
            ))}
          </div>

          {/* Summary */}
          <div className="bg-gray-50 border border-gray-200 rounded-xl p-4 flex flex-wrap gap-6 print:hidden">
            <div className="text-center">
              <p className="text-2xl font-bold text-orange-600">{pois.length}</p>
              <p className="text-xs text-gray-500">POI</p>
            </div>
            <div className="text-center">
              <p className="text-2xl font-bold text-green-600">{pois.filter(p => p.qrCode).length}</p>
              <p className="text-xs text-gray-500">Có mã QR</p>
            </div>
            <div className="text-center">
              <p className="text-2xl font-bold text-blue-600">{pois.filter(p => !p.qrCode).length}</p>
              <p className="text-xs text-gray-500">Dùng mã tự động</p>
            </div>
          </div>
        </>
      )}

      {/* Print styles */}
      <style>{`
        @media print {
          body { background: white !important; }
          .print\\:hidden { display: none !important; }
          .print\\:break-inside-avoid { break-inside: avoid; }
          @page { size: A4; margin: 15mm; }
        }
      `}</style>
    </div>
  );
}
