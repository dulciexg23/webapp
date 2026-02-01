import { Switch, Route, Router as WouterRouter } from "wouter";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { Toaster } from "@/components/ui/toaster";
import { TooltipProvider } from "@/components/ui/tooltip";
import NotFound from "@/pages/not-found";
import { Layout } from "@/components/layout";

import DashboardPage from "@/pages/dashboard";
import ToursPage from "@/pages/tours";
import PoisPage from "@/pages/pois";
import PoiDetailPage from "@/pages/poi-detail";
import HistoryPage from "@/pages/history";
import MobileDemoPage from "@/pages/mobile-demo";
import QrCodesPage from "@/pages/qr-codes";
import AudioPage from "@/pages/audio";
import TranslationsPage from "@/pages/translations";

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: false,
      refetchOnWindowFocus: false,
    },
  },
});

function Router() {
  return (
    <Switch>
      <Route path="/app-demo" component={MobileDemoPage} />
      <Route path="/mobile-demo" component={MobileDemoPage} />
      <Route>
        <Layout>
          <Switch>
            <Route path="/" component={DashboardPage} />
            <Route path="/tours" component={ToursPage} />
            <Route path="/pois" component={PoisPage} />
            <Route path="/pois/:id" component={PoiDetailPage} />
            <Route path="/audio" component={AudioPage} />
            <Route path="/translations" component={TranslationsPage} />
            <Route path="/qr-codes" component={QrCodesPage} />
            <Route path="/history" component={HistoryPage} />
            <Route component={NotFound} />
          </Switch>
        </Layout>
      </Route>
    </Switch>
  );
}

function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <TooltipProvider>
        <WouterRouter base={import.meta.env.BASE_URL.replace(/\/$/, "")}>
          <Router />
        </WouterRouter>
        <Toaster />
      </TooltipProvider>
    </QueryClientProvider>
  );
}

export default App;
