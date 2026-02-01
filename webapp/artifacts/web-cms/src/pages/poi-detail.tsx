import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { api, Translation, AudioFile } from "@/lib/api";
import { useParams, Link } from "wouter";
import { Button } from "@/components/ui/button";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Card, CardContent, CardHeader, CardTitle, CardDescription } from "@/components/ui/card";
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogTrigger, DialogFooter } from "@/components/ui/dialog";
import { Form, FormControl, FormField, FormItem, FormLabel, FormMessage } from "@/components/ui/form";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import * as z from "zod";
import { useState } from "react";
import { Plus, Edit2, Trash2, ArrowLeft, Volume2 } from "lucide-react";
import { useToast } from "@/hooks/use-toast";
import { Skeleton } from "@/components/ui/skeleton";
import { AlertDialog, AlertDialogAction, AlertDialogCancel, AlertDialogContent, AlertDialogDescription, AlertDialogFooter, AlertDialogHeader, AlertDialogTitle, AlertDialogTrigger } from "@/components/ui/alert-dialog";

export default function PoiDetailPage() {
  const params = useParams();
  const poiId = Number(params.id);

  const { data: poi, isLoading: loadingPoi } = useQuery({
    queryKey: ["poi", poiId],
    queryFn: () => api.getPoi(poiId),
    enabled: !!poiId,
  });

  const { data: translations, isLoading: loadingTrans } = useQuery({
    queryKey: ["translations", poiId],
    queryFn: () => api.listTranslations(poiId),
    enabled: !!poiId,
  });

  const { data: audios, isLoading: loadingAudio } = useQuery({
    queryKey: ["audio", poiId],
    queryFn: () => api.listAudio(poiId),
    enabled: !!poiId,
  });

  const { data: languages } = useQuery({
    queryKey: ["languages"],
    queryFn: api.listLanguages,
  });

  if (loadingPoi) return <div className="space-y-4"><Skeleton className="h-10 w-1/3" /><Skeleton className="h-64 w-full" /></div>;
  if (!poi) return <div>Không tìm thấy POI</div>;

  return (
    <div className="space-y-6">
      <div>
        <Link href="/pois" className="inline-flex items-center text-sm text-muted-foreground hover:text-primary mb-4 transition-colors">
          <ArrowLeft className="mr-2 h-4 w-4" />
          Quay lại danh sách POI
        </Link>
        <h1 className="text-3xl font-serif font-bold">{poi.name}</h1>
        <p className="text-muted-foreground mt-1">Tọa độ: {poi.lat}, {poi.lng} • Bán kính: {poi.radius}m</p>
      </div>

      <Tabs defaultValue="translations" className="w-full">
        <TabsList className="grid w-full grid-cols-2 max-w-md">
          <TabsTrigger value="translations">Nội dung / Bản dịch</TabsTrigger>
          <TabsTrigger value="audio">File Audio</TabsTrigger>
        </TabsList>
        
        <TabsContent value="translations" className="mt-6 space-y-4">
          <div className="flex justify-between items-center">
            <h2 className="text-xl font-semibold">Các bản dịch nội dung</h2>
            <TranslationFormDialog poiId={poiId} languages={languages || []} />
          </div>
          
          {loadingTrans ? (
            <Skeleton className="h-40 w-full" />
          ) : translations?.length === 0 ? (
            <Card>
              <CardContent className="py-10 text-center text-muted-foreground">
                Chưa có bản dịch nào. Hãy thêm nội dung thuyết minh.
              </CardContent>
            </Card>
          ) : (
            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
              {translations?.map(trans => (
                <Card key={trans.id}>
                  <CardHeader className="pb-3 flex flex-row items-start justify-between space-y-0">
                    <div>
                      <CardTitle className="text-lg">
                        {languages?.find(l => l.code === trans.languageCode)?.name || trans.languageCode.toUpperCase()}
                      </CardTitle>
                      {trans.title && <CardDescription className="mt-1">{trans.title}</CardDescription>}
                    </div>
                    <div className="flex gap-1">
                      <TranslationFormDialog poiId={poiId} languages={languages || []} translation={trans} />
                      <DeleteTranslationDialog id={trans.id} language={trans.languageCode} />
                    </div>
                  </CardHeader>
                  <CardContent>
                    <p className="text-sm text-foreground/80 line-clamp-4 whitespace-pre-wrap">
                      {trans.narrativeText}
                    </p>
                  </CardContent>
                </Card>
              ))}
            </div>
          )}
        </TabsContent>

        <TabsContent value="audio" className="mt-6 space-y-4">
          <div className="flex justify-between items-center">
            <h2 className="text-xl font-semibold">Quản lý Audio</h2>
            <AudioFormDialog poiId={poiId} languages={languages || []} />
          </div>

          {loadingAudio ? (
            <Skeleton className="h-40 w-full" />
          ) : audios?.length === 0 ? (
            <Card>
              <CardContent className="py-10 text-center text-muted-foreground">
                Chưa có file audio nào cho điểm này.
              </CardContent>
            </Card>
          ) : (
            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
              {audios?.map(audio => (
                <Card key={audio.id}>
                  <CardContent className="p-4 flex items-center justify-between">
                    <div className="flex items-center gap-4">
                      <div className="h-10 w-10 rounded-full bg-primary/10 flex items-center justify-center">
                        <Volume2 className="h-5 w-5 text-primary" />
                      </div>
                      <div>
                        <div className="font-medium">
                          {languages?.find(l => l.code === audio.languageCode)?.name || audio.languageCode.toUpperCase()}
                        </div>
                        {audio.durationSeconds && (
                          <div className="text-xs text-muted-foreground">
                            Thời lượng: {audio.durationSeconds}s
                          </div>
                        )}
                      </div>
                    </div>
                    <div className="flex items-center gap-2">
                      <Button variant="outline" size="sm" asChild>
                        <a href={audio.fileUrl} target="_blank" rel="noopener noreferrer">Nghe thử</a>
                      </Button>
                      <DeleteAudioDialog id={audio.id} language={audio.languageCode} />
                    </div>
                  </CardContent>
                </Card>
              ))}
            </div>
          )}
        </TabsContent>
      </Tabs>
    </div>
  );
}

// TRANSLATION FORM
const transSchema = z.object({
  languageCode: z.string().min(1, "Chọn ngôn ngữ"),
  title: z.string().optional(),
  narrativeText: z.string().min(1, "Nhập nội dung thuyết minh"),
});

function TranslationFormDialog({ poiId, languages, translation }: { poiId: number, languages: any[], translation?: Translation }) {
  const [open, setOpen] = useState(false);
  const queryClient = useQueryClient();
  const { toast } = useToast();
  const isEditing = !!translation;

  const form = useForm<z.infer<typeof transSchema>>({
    resolver: zodResolver(transSchema),
    defaultValues: {
      languageCode: translation?.languageCode || "",
      title: translation?.title || "",
      narrativeText: translation?.narrativeText || "",
    },
  });

  const mutation = useMutation({
    mutationFn: (data: z.infer<typeof transSchema>) => 
      isEditing 
        ? api.updateTranslation(translation!.id, data)
        : api.createTranslation({ ...data, poiId }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["translations", poiId] });
      setOpen(false);
      if (!isEditing) form.reset();
      toast({ title: isEditing ? "Đã cập nhật bản dịch" : "Đã thêm bản dịch" });
    },
  });

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <DialogTrigger asChild>
        {isEditing ? (
          <Button variant="ghost" size="icon" className="h-8 w-8"><Edit2 className="h-4 w-4" /></Button>
        ) : (
          <Button><Plus className="mr-2 h-4 w-4" /> Thêm Bản Dịch</Button>
        )}
      </DialogTrigger>
      <DialogContent className="sm:max-w-[600px]">
        <DialogHeader>
          <DialogTitle>{isEditing ? "Cập nhật bản dịch" : "Thêm bản dịch mới"}</DialogTitle>
        </DialogHeader>
        <Form {...form}>
          <form onSubmit={form.handleSubmit((d) => mutation.mutate(d))} className="space-y-4">
            <FormField
              control={form.control}
              name="languageCode"
              render={({ field }) => (
                <FormItem>
                  <FormLabel>Ngôn ngữ</FormLabel>
                  <Select value={field.value} onValueChange={field.onChange} disabled={isEditing}>
                    <FormControl><SelectTrigger><SelectValue placeholder="Chọn ngôn ngữ" /></SelectTrigger></FormControl>
                    <SelectContent>
                      {languages.map(l => (
                        <SelectItem key={l.code} value={l.code}>{l.name} ({l.nativeName})</SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                  <FormMessage />
                </FormItem>
              )}
            />
            <FormField
              control={form.control}
              name="title"
              render={({ field }) => (
                <FormItem>
                  <FormLabel>Tiêu đề (tùy chọn)</FormLabel>
                  <FormControl><Input {...field} /></FormControl>
                  <FormMessage />
                </FormItem>
              )}
            />
            <FormField
              control={form.control}
              name="narrativeText"
              render={({ field }) => (
                <FormItem>
                  <FormLabel>Nội dung thuyết minh</FormLabel>
                  <FormControl><Textarea className="min-h-[200px]" {...field} /></FormControl>
                  <FormMessage />
                </FormItem>
              )}
            />
            <DialogFooter>
              <Button type="submit" disabled={mutation.isPending}>Lưu</Button>
            </DialogFooter>
          </form>
        </Form>
      </DialogContent>
    </Dialog>
  );
}

// DELETE TRANSLATION
function DeleteTranslationDialog({ id, language }: { id: number, language: string }) {
  const queryClient = useQueryClient();
  const { toast } = useToast();
  const mutation = useMutation({
    mutationFn: () => api.deleteTranslation(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["translations"] });
      toast({ title: "Đã xóa bản dịch" });
    },
  });

  return (
    <AlertDialog>
      <AlertDialogTrigger asChild>
        <Button variant="ghost" size="icon" className="h-8 w-8 text-destructive"><Trash2 className="h-4 w-4" /></Button>
      </AlertDialogTrigger>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Xóa bản dịch {language}?</AlertDialogTitle>
          <AlertDialogDescription>Không thể hoàn tác.</AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel>Hủy</AlertDialogCancel>
          <AlertDialogAction onClick={() => mutation.mutate()} className="bg-destructive text-destructive-foreground">Xóa</AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}

// AUDIO FORM
const audioSchema = z.object({
  languageCode: z.string().min(1, "Chọn ngôn ngữ"),
  fileUrl: z.string().url("URL không hợp lệ"),
  durationSeconds: z.coerce.number().optional(),
});

function AudioFormDialog({ poiId, languages }: { poiId: number, languages: any[] }) {
  const [open, setOpen] = useState(false);
  const queryClient = useQueryClient();
  const { toast } = useToast();

  const form = useForm<z.infer<typeof audioSchema>>({
    resolver: zodResolver(audioSchema),
    defaultValues: { languageCode: "", fileUrl: "", durationSeconds: 0 },
  });

  const mutation = useMutation({
    mutationFn: (data: z.infer<typeof audioSchema>) => api.createAudio({ ...data, poiId }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["audio", poiId] });
      setOpen(false);
      form.reset();
      toast({ title: "Đã thêm file audio" });
    },
  });

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <DialogTrigger asChild>
        <Button><Plus className="mr-2 h-4 w-4" /> Thêm Audio</Button>
      </DialogTrigger>
      <DialogContent>
        <DialogHeader><DialogTitle>Thêm File Audio</DialogTitle></DialogHeader>
        <Form {...form}>
          <form onSubmit={form.handleSubmit((d) => mutation.mutate(d))} className="space-y-4">
            <FormField
              control={form.control}
              name="languageCode"
              render={({ field }) => (
                <FormItem>
                  <FormLabel>Ngôn ngữ</FormLabel>
                  <Select value={field.value} onValueChange={field.onChange}>
                    <FormControl><SelectTrigger><SelectValue placeholder="Chọn ngôn ngữ" /></SelectTrigger></FormControl>
                    <SelectContent>
                      {languages.map(l => (
                        <SelectItem key={l.code} value={l.code}>{l.name}</SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                  <FormMessage />
                </FormItem>
              )}
            />
            <FormField
              control={form.control}
              name="fileUrl"
              render={({ field }) => (
                <FormItem>
                  <FormLabel>URL File (mp3/wav)</FormLabel>
                  <FormControl><Input placeholder="https://..." {...field} /></FormControl>
                  <FormMessage />
                </FormItem>
              )}
            />
            <FormField
              control={form.control}
              name="durationSeconds"
              render={({ field }) => (
                <FormItem>
                  <FormLabel>Thời lượng (giây)</FormLabel>
                  <FormControl><Input type="number" {...field} /></FormControl>
                  <FormMessage />
                </FormItem>
              )}
            />
            <DialogFooter>
              <Button type="submit" disabled={mutation.isPending}>Lưu</Button>
            </DialogFooter>
          </form>
        </Form>
      </DialogContent>
    </Dialog>
  );
}

// DELETE AUDIO
function DeleteAudioDialog({ id, language }: { id: number, language: string }) {
  const queryClient = useQueryClient();
  const { toast } = useToast();
  const mutation = useMutation({
    mutationFn: () => api.deleteAudio(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["audio"] });
      toast({ title: "Đã xóa file audio" });
    },
  });

  return (
    <AlertDialog>
      <AlertDialogTrigger asChild>
        <Button variant="ghost" size="icon" className="h-8 w-8 text-destructive"><Trash2 className="h-4 w-4" /></Button>
      </AlertDialogTrigger>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Xóa audio {language}?</AlertDialogTitle>
          <AlertDialogDescription>Không thể hoàn tác.</AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel>Hủy</AlertDialogCancel>
          <AlertDialogAction onClick={() => mutation.mutate()} className="bg-destructive text-destructive-foreground">Xóa</AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
