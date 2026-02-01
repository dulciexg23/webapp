import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { api, Tour } from "@/lib/api";
import { Button } from "@/components/ui/button";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogTrigger, DialogFooter } from "@/components/ui/dialog";
import { Form, FormControl, FormField, FormItem, FormLabel, FormMessage } from "@/components/ui/form";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { Switch } from "@/components/ui/switch";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import * as z from "zod";
import { useState } from "react";
import { Plus, Edit2, Trash2 } from "lucide-react";
import { useToast } from "@/hooks/use-toast";
import { Badge } from "@/components/ui/badge";
import { AlertDialog, AlertDialogAction, AlertDialogCancel, AlertDialogContent, AlertDialogDescription, AlertDialogFooter, AlertDialogHeader, AlertDialogTitle, AlertDialogTrigger } from "@/components/ui/alert-dialog";

const formSchema = z.object({
  name: z.string().min(1, "Vui lòng nhập tên tour"),
  description: z.string().optional(),
  streetName: z.string().min(1, "Vui lòng nhập tên đường"),
  isActive: z.boolean().default(true),
});

type FormValues = z.infer<typeof formSchema>;

export default function ToursPage() {
  const { data: tours, isLoading } = useQuery({
    queryKey: ["tours"],
    queryFn: api.listTours,
  });

  return (
    <div className="space-y-6">
      <div className="flex justify-between items-center">
        <div>
          <h1 className="text-3xl font-serif font-bold">Quản lý Tour</h1>
          <p className="text-muted-foreground mt-1">Quản lý các tuyến đường tham quan</p>
        </div>
        <TourFormDialog />
      </div>

      <div className="bg-card rounded-xl border border-border shadow-sm overflow-hidden">
        <Table>
          <TableHeader>
            <TableRow className="bg-muted/50">
              <TableHead>Tên Tour</TableHead>
              <TableHead>Tuyến đường</TableHead>
              <TableHead>Số điểm POI</TableHead>
              <TableHead>Trạng thái</TableHead>
              <TableHead className="text-right">Thao tác</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {isLoading ? (
              <TableRow>
                <TableCell colSpan={5} className="text-center py-8">Đang tải...</TableCell>
              </TableRow>
            ) : tours?.length === 0 ? (
              <TableRow>
                <TableCell colSpan={5} className="text-center py-8 text-muted-foreground">Chưa có tour nào</TableCell>
              </TableRow>
            ) : (
              tours?.map((tour) => (
                <TableRow key={tour.id}>
                  <TableCell className="font-medium">{tour.name}</TableCell>
                  <TableCell>{tour.streetName}</TableCell>
                  <TableCell>
                    <Badge variant="outline">{tour.totalPois}</Badge>
                  </TableCell>
                  <TableCell>
                    <Badge variant={tour.isActive ? "default" : "secondary"}>
                      {tour.isActive ? "Hoạt động" : "Tạm ẩn"}
                    </Badge>
                  </TableCell>
                  <TableCell className="text-right">
                    <div className="flex justify-end gap-2">
                      <TourFormDialog tour={tour} />
                      <DeleteTourDialog id={tour.id} name={tour.name} />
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

function TourFormDialog({ tour }: { tour?: Tour }) {
  const [open, setOpen] = useState(false);
  const queryClient = useQueryClient();
  const { toast } = useToast();
  const isEditing = !!tour;

  const form = useForm<FormValues>({
    resolver: zodResolver(formSchema),
    defaultValues: {
      name: tour?.name || "",
      description: tour?.description || "",
      streetName: tour?.streetName || "",
      isActive: tour?.isActive ?? true,
    },
  });

  const createMutation = useMutation({
    mutationFn: (data: FormValues) => api.createTour(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["tours"] });
      setOpen(false);
      form.reset();
      toast({ title: "Tạo tour thành công" });
    },
  });

  const updateMutation = useMutation({
    mutationFn: (data: FormValues) => api.updateTour(tour!.id, data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["tours"] });
      setOpen(false);
      toast({ title: "Cập nhật tour thành công" });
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
            <Plus className="mr-2 h-4 w-4" /> Thêm Tour
          </Button>
        )}
      </DialogTrigger>
      <DialogContent className="sm:max-w-[425px]">
        <DialogHeader>
          <DialogTitle>{isEditing ? "Cập nhật Tour" : "Thêm Tour mới"}</DialogTitle>
        </DialogHeader>
        <Form {...form}>
          <form onSubmit={form.handleSubmit(onSubmit)} className="space-y-4">
            <FormField
              control={form.control}
              name="name"
              render={({ field }) => (
                <FormItem>
                  <FormLabel>Tên tour</FormLabel>
                  <FormControl>
                    <Input placeholder="Vd: Tour Ẩm Thực Tối" {...field} />
                  </FormControl>
                  <FormMessage />
                </FormItem>
              )}
            />
            <FormField
              control={form.control}
              name="streetName"
              render={({ field }) => (
                <FormItem>
                  <FormLabel>Tên đường</FormLabel>
                  <FormControl>
                    <Input placeholder="Vd: Vĩnh Khánh" {...field} />
                  </FormControl>
                  <FormMessage />
                </FormItem>
              )}
            />
            <FormField
              control={form.control}
              name="description"
              render={({ field }) => (
                <FormItem>
                  <FormLabel>Mô tả (tùy chọn)</FormLabel>
                  <FormControl>
                    <Textarea placeholder="Mô tả ngắn về tour này..." {...field} />
                  </FormControl>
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
                      Hiển thị tour này trên ứng dụng mobile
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
                {isEditing ? "Lưu thay đổi" : "Tạo tour"}
              </Button>
            </DialogFooter>
          </form>
        </Form>
      </DialogContent>
    </Dialog>
  );
}

function DeleteTourDialog({ id, name }: { id: number; name: string }) {
  const queryClient = useQueryClient();
  const { toast } = useToast();

  const deleteMutation = useMutation({
    mutationFn: () => api.deleteTour(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["tours"] });
      toast({ title: "Đã xóa tour" });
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
          <AlertDialogTitle>Xóa tour {name}?</AlertDialogTitle>
          <AlertDialogDescription>
            Hành động này không thể hoàn tác. Các điểm POI thuộc tour này có thể bị ảnh hưởng.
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
