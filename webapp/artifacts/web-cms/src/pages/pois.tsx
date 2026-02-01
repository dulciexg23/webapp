import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { api, Poi } from "@/lib/api";
import { Button } from "@/components/ui/button";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogTrigger, DialogFooter } from "@/components/ui/dialog";
import { Form, FormControl, FormField, FormItem, FormLabel, FormMessage } from "@/components/ui/form";
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Switch } from "@/components/ui/switch";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import * as z from "zod";
import { useState } from "react";
import { Plus, Edit2, Trash2, Eye } from "lucide-react";
import { useToast } from "@/hooks/use-toast";
import { Badge } from "@/components/ui/badge";
import { Link } from "wouter";
import { AlertDialog, AlertDialogAction, AlertDialogCancel, AlertDialogContent, AlertDialogDescription, AlertDialogFooter, AlertDialogHeader, AlertDialogTitle, AlertDialogTrigger } from "@/components/ui/alert-dialog";

const formSchema = z.object({
  name: z.string().min(1, "Vui lòng nhập tên điểm"),
  description: z.string().optional(),
  lat: z.coerce.number(),
  lng: z.coerce.number(),
  radius: z.coerce.number().min(1, "Bán kính tối thiểu 1m"),
  priority: z.coerce.number().int(),
  tourId: z.coerce.number().optional(),
  isActive: z.boolean().default(true),
});

type FormValues = z.infer<typeof formSchema>;

export default function PoisPage() {
  const [selectedTour, setSelectedTour] = useState<string>("all");

  const { data: tours } = useQuery({
    queryKey: ["tours"],
    queryFn: api.listTours,
  });

  const { data: pois, isLoading } = useQuery({
    queryKey: ["pois", selectedTour],
    queryFn: () => api.listPois(selectedTour === "all" ? undefined : Number(selectedTour)),
  });

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row justify-between items-start sm:items-center gap-4">
        <div>
          <h1 className="text-3xl font-serif font-bold">Điểm Thuyết Minh (POI)</h1>
          <p className="text-muted-foreground mt-1">Quản lý các điểm phát audio trên tuyến đường</p>
        </div>
        <div className="flex gap-4 items-center w-full sm:w-auto">
          <Select value={selectedTour} onValueChange={setSelectedTour}>
            <SelectTrigger className="w-[180px]">
              <SelectValue placeholder="Lọc theo Tour" />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="all">Tất cả Tour</SelectItem>
              {tours?.map(t => (
                <SelectItem key={t.id} value={t.id.toString()}>{t.name}</SelectItem>
              ))}
            </SelectContent>
          </Select>
          <PoiFormDialog />
        </div>
      </div>

      <div className="bg-card rounded-xl border border-border shadow-sm overflow-hidden">
        <Table>
          <TableHeader>
            <TableRow className="bg-muted/50">
              <TableHead>Tên điểm</TableHead>
              <TableHead>Tọa độ (Lat, Lng)</TableHead>
              <TableHead>Bán kính</TableHead>
              <TableHead>Trạng thái</TableHead>
              <TableHead className="text-right">Thao tác</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {isLoading ? (
              <TableRow>
                <TableCell colSpan={5} className="text-center py-8">Đang tải...</TableCell>
              </TableRow>
            ) : pois?.length === 0 ? (
              <TableRow>
                <TableCell colSpan={5} className="text-center py-8 text-muted-foreground">Chưa có POI nào</TableCell>
              </TableRow>
            ) : (
              pois?.map((poi) => (
                <TableRow key={poi.id}>
                  <TableCell className="font-medium">
                    <Link href={`/pois/${poi.id}`} className="text-primary hover:underline">
                      {poi.name}
                    </Link>
                  </TableCell>
                  <TableCell className="font-mono text-sm text-muted-foreground">
                    {poi.lat.toFixed(5)}, {poi.lng.toFixed(5)}
                  </TableCell>
                  <TableCell>{poi.radius}m</TableCell>
                  <TableCell>
                    <Badge variant={poi.isActive ? "default" : "secondary"}>
                      {poi.isActive ? "Hoạt động" : "Tạm ẩn"}
                    </Badge>
                  </TableCell>
                  <TableCell className="text-right">
                    <div className="flex justify-end gap-1">
                      <Link 
                        href={`/pois/${poi.id}`}
                        className="inline-flex items-center justify-center whitespace-nowrap rounded-md text-sm font-medium ring-offset-background transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2 disabled:pointer-events-none disabled:opacity-50 hover:bg-accent hover:text-accent-foreground h-8 w-8 text-muted-foreground hover:text-primary"
                      >
                        <Eye className="h-4 w-4" />
                      </Link>
                      <PoiFormDialog poi={poi} />
                      <DeletePoiDialog id={poi.id} name={poi.name} />
                    </div>
                  </TableCell>
                </TableRow>
              ))
            )}
          </TableBody>
        </Table>
      </div>
    </div>
  );
}

function PoiFormDialog({ poi }: { poi?: Poi }) {
  const [open, setOpen] = useState(false);
  const queryClient = useQueryClient();
  const { toast } = useToast();
  const isEditing = !!poi;

  const { data: tours } = useQuery({
    queryKey: ["tours"],
    queryFn: api.listTours,
  });

  const form = useForm<FormValues>({
    resolver: zodResolver(formSchema),
    defaultValues: {
      name: poi?.name || "",
      description: poi?.description || "",
      lat: poi?.lat || 10.762622,
      lng: poi?.lng || 106.660172,
      radius: poi?.radius || 20,
      priority: poi?.priority || 1,
      tourId: poi?.tourId,
      isActive: poi?.isActive ?? true,
    },
  });

  const createMutation = useMutation({
    mutationFn: (data: FormValues) => api.createPoi(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["pois"] });
      setOpen(false);
      form.reset();
      toast({ title: "Tạo POI thành công" });
    },
  });

  const updateMutation = useMutation({
    mutationFn: (data: FormValues) => api.updatePoi(poi!.id, data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["pois"] });
      queryClient.invalidateQueries({ queryKey: ["poi", poi?.id] });
      setOpen(false);
      toast({ title: "Cập nhật POI thành công" });
    },
  });

  const onSubmit = (data: FormValues) => {
    if (isEditing) {
      updateMutation.mutate(data);
    } else {
      createMutation.mutate(data);
    }
  };

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <DialogTrigger asChild>
        {isEditing ? (
          <Button variant="ghost" size="icon" className="h-8 w-8 text-muted-foreground hover:text-primary">
            <Edit2 className="h-4 w-4" />
          </Button>
        ) : (
          <Button>
            <Plus className="mr-2 h-4 w-4" /> Thêm POI
          </Button>
        )}
      </DialogTrigger>
      <DialogContent className="sm:max-w-[500px]">
        <DialogHeader>
          <DialogTitle>{isEditing ? "Cập nhật POI" : "Thêm POI mới"}</DialogTitle>
        </DialogHeader>
        <Form {...form}>
          <form onSubmit={form.handleSubmit(onSubmit)} className="space-y-4">
            <FormField
              control={form.control}
              name="name"
              render={({ field }) => (
                <FormItem>
                  <FormLabel>Tên địa điểm</FormLabel>
                  <FormControl>
                    <Input placeholder="Vd: Quán Ốc Oanh" {...field} />
                  </FormControl>
                  <FormMessage />
                </FormItem>
              )}
            />
            
            <div className="grid grid-cols-2 gap-4">
              <FormField
                control={form.control}
                name="lat"
                render={({ field }) => (
                  <FormItem>
                    <FormLabel>Vĩ độ (Latitude)</FormLabel>
                    <FormControl>
                      <Input type="number" step="any" {...field} />
                    </FormControl>
                    <FormMessage />
                  </FormItem>
                )}
              />
              <FormField
                control={form.control}
                name="lng"
                render={({ field }) => (
                  <FormItem>
                    <FormLabel>Kinh độ (Longitude)</FormLabel>
                    <FormControl>
                      <Input type="number" step="any" {...field} />
                    </FormControl>
                    <FormMessage />
                  </FormItem>
                )}
              />
            </div>

            <div className="grid grid-cols-2 gap-4">
              <FormField
                control={form.control}
                name="radius"
                render={({ field }) => (
                  <FormItem>
                    <FormLabel>Bán kính kích hoạt (m)</FormLabel>
                    <FormControl>
                      <Input type="number" {...field} />
                    </FormControl>
                    <FormMessage />
                  </FormItem>
                )}
              />
              <FormField
                control={form.control}
                name="priority"
                render={({ field }) => (
                  <FormItem>
                    <FormLabel>Độ ưu tiên</FormLabel>
                    <FormControl>
                      <Input type="number" {...field} />
                    </FormControl>
                    <FormMessage />
                  </FormItem>
                )}
              />
            </div>

            <FormField
              control={form.control}
              name="tourId"
              render={({ field }) => (
                <FormItem>
                  <FormLabel>Thuộc Tour</FormLabel>
                  <Select 
                    value={field.value?.toString() || ""} 
                    onValueChange={(val) => field.onChange(val ? Number(val) : undefined)}
                  >
                    <FormControl>
                      <SelectTrigger>
                        <SelectValue placeholder="Chọn tour" />
                      </SelectTrigger>
                    </FormControl>
                    <SelectContent>
                      {tours?.map(t => (
                        <SelectItem key={t.id} value={t.id.toString()}>{t.name}</SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                  <FormMessage />
                </FormItem>
              )}
            />

            <FormField
              control={form.control}
              name="isActive"
              render={({ field }) => (
                <FormItem className="flex flex-row items-center justify-between rounded-lg border p-4">
                  <div className="space-y-0.5">
                    <FormLabel className="text-base">Hoạt động</FormLabel>
                    <div className="text-sm text-muted-foreground">
                      Bật để kích hoạt GPS cho điểm này
                    </div>
                  </div>
                  <FormControl>
                    <Switch checked={field.value} onCheckedChange={field.onChange} />
                  </FormControl>
                </FormItem>
              )}
            />
            <DialogFooter>
              <Button type="submit" disabled={createMutation.isPending || updateMutation.isPending}>
                {isEditing ? "Lưu thay đổi" : "Tạo POI"}
              </Button>
            </DialogFooter>
          </form>
        </Form>
      </DialogContent>
    </Dialog>
  );
}

function DeletePoiDialog({ id, name }: { id: number; name: string }) {
  const queryClient = useQueryClient();
  const { toast } = useToast();

  const deleteMutation = useMutation({
    mutationFn: () => api.deletePoi(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["pois"] });
      toast({ title: "Đã xóa POI" });
    },
  });

  return (
    <AlertDialog>
      <AlertDialogTrigger asChild>
        <Button variant="ghost" size="icon" className="h-8 w-8 text-muted-foreground hover:text-destructive">
          <Trash2 className="h-4 w-4" />
        </Button>
      </AlertDialogTrigger>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Xóa điểm {name}?</AlertDialogTitle>
          <AlertDialogDescription>
            Tất cả bản dịch và file audio liên quan sẽ bị xóa vĩnh viễn. Không thể hoàn tác.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel>Hủy</AlertDialogCancel>
          <AlertDialogAction 
            onClick={() => deleteMutation.mutate()}
            className="bg-destructive text-destructive-foreground hover:bg-destructive/90"
          >
            Xóa
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
