export default function MobileDemoPage() {
  return (
    <main className="min-h-screen bg-[radial-gradient(circle_at_top,_rgba(251,146,60,0.22),_transparent_32%),linear-gradient(180deg,_#fff7ed_0%,_#f8fafc_55%,_#e2e8f0_100%)] px-4 py-10">
      <div className="mx-auto grid max-w-6xl gap-8 lg:grid-cols-[0.92fr_1.08fr]">
        <section className="rounded-[32px] border border-white/70 bg-white/70 p-8 shadow-[0_25px_80px_rgba(15,23,42,0.12)] backdrop-blur">
          <p className="text-xs font-semibold uppercase tracking-[0.32em] text-orange-500">Mobile Demo</p>
          <h1 className="mt-4 font-serif text-4xl font-bold text-slate-950">Ban do geofence da nang cap</h1>
          <p className="mt-3 text-sm leading-6 text-slate-600">
            Mockup nay mo ta giao dien app theo huong san pham hon: co map sach, the thong tin gan nhat,
            trang thai GPS live, chip POI de doc va mat do mau ro rang cho tung vung kich hoat.
          </p>

          <div className="mt-8 grid gap-4 sm:grid-cols-2">
            <FeatureCard title="Map dep hon" text="Nen gradient, card noi, marker pulse va mau geofence co chu dich." />
            <FeatureCard title="Audio thu san" text="UI uu tien nghe file da cache truoc khi fallback sang TTS." />
            <FeatureCard title="QR code" text="App doc duoc QR thuong, QR URL va mot so payload co query / JSON." />
            <FeatureCard title="Offline SQLite" text="Du lieu POI, translation, audio va history local hoat dong ngay ca khi mat mang." />
          </div>
        </section>

        <section className="rounded-[40px] border border-white/70 bg-white/60 p-4 shadow-[0_25px_80px_rgba(15,23,42,0.18)] backdrop-blur">
          <img
            src="/geofence-map-demo.png"
            alt="Giao dien ban do geofence da nang cap"
            className="h-auto w-full rounded-[32px]"
          />
        </section>
      </div>
    </main>
  );
}

function FeatureCard({ title, text }: { title: string; text: string }) {
  return (
    <div className="rounded-3xl border border-slate-200 bg-slate-50/70 p-4">
      <p className="text-sm font-semibold text-slate-950">{title}</p>
      <p className="mt-2 text-sm leading-6 text-slate-600">{text}</p>
    </div>
  );
}
