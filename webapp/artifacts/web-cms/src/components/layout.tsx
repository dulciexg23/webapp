import { Link, useLocation } from "wouter";
import { cn } from "@/lib/utils";
import { 
  LayoutDashboard, 
  Map, 
  MapPin, 
  History, 
  Menu,
  QrCode,
  Volume2,
  Languages
} from "lucide-react";
import { useState } from "react";
import { Button } from "./ui/button";
import { Sheet, SheetContent, SheetTrigger } from "./ui/sheet";

const navigation = [
  { name: "Dashboard", href: "/", icon: LayoutDashboard },
  { name: "Tours", href: "/tours", icon: Map },
  { name: "POIs", href: "/pois", icon: MapPin },
  { name: "Audio", href: "/audio", icon: Volume2 },
  { name: "Bản Dịch", href: "/translations", icon: Languages },
  { name: "Mã QR", href: "/qr-codes", icon: QrCode },
  { name: "History", href: "/history", icon: History },
];

export function Layout({ children }: { children: React.ReactNode }) {
  const [location] = useLocation();
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);

  const NavLinks = () => (
    <nav className="space-y-1">
      {navigation.map((item) => {
        const isActive = location === item.href || (item.href !== "/" && location.startsWith(item.href));
        return (
          <Link
            key={item.name}
            href={item.href}
            onClick={() => setMobileMenuOpen(false)}
            className={cn(
              "group flex items-center px-3 py-2.5 text-sm font-medium rounded-md transition-colors",
              isActive
                ? "bg-primary/10 text-primary"
                : "text-muted-foreground hover:bg-muted hover:text-foreground"
            )}
          >
            <item.icon
              className={cn(
                "mr-3 flex-shrink-0 h-5 w-5",
                isActive ? "text-primary" : "text-muted-foreground group-hover:text-foreground"
              )}
              aria-hidden="true"
            />
            {item.name}
          </Link>
        );
      })}
    </nav>
  );

  return (
    <div className="min-h-screen bg-background flex">
      {/* Desktop Sidebar */}
      <div className="hidden lg:flex lg:w-64 lg:flex-col lg:fixed lg:inset-y-0">
        <div className="flex flex-col flex-grow bg-sidebar border-r border-sidebar-border">
          <div className="flex items-center h-16 flex-shrink-0 px-6 bg-sidebar">
            <h1 className="text-xl font-serif font-bold text-sidebar-foreground">
              Vĩnh Khánh Tour
            </h1>
          </div>
          <div className="flex-1 flex flex-col overflow-y-auto px-4 py-4">
            <NavLinks />
          </div>
        </div>
      </div>

      {/* Mobile header */}
      <div className="lg:hidden fixed top-0 left-0 right-0 z-10 flex items-center justify-between h-16 bg-sidebar border-b border-sidebar-border px-4">
        <h1 className="text-lg font-serif font-bold text-sidebar-foreground">
          Vĩnh Khánh Tour
        </h1>
        <Sheet open={mobileMenuOpen} onOpenChange={setMobileMenuOpen}>
          <SheetTrigger asChild>
            <Button variant="ghost" size="icon" className="text-sidebar-foreground">
              <Menu className="h-6 w-6" />
            </Button>
          </SheetTrigger>
          <SheetContent side="left" className="w-[280px] bg-sidebar p-0">
            <div className="flex items-center h-16 px-6 border-b border-sidebar-border">
              <h1 className="text-xl font-serif font-bold text-sidebar-foreground">
                Vĩnh Khánh Tour
              </h1>
            </div>
            <div className="p-4">
              <NavLinks />
            </div>
          </SheetContent>
        </Sheet>
      </div>

      {/* Main content */}
      <main className="flex-1 lg:pl-64 flex flex-col pt-16 lg:pt-0">
        <div className="flex-1 p-6 lg:p-8 max-w-7xl mx-auto w-full">
          {children}
        </div>
      </main>
    </div>
  );
}
