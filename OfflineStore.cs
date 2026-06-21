using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace StoreSystem.Desktop
{
    // ═══════════════════════════════════════════════════════════════════
    //  OFFLINE KASSA — LOKAL XOTIRA VA SINXRON (TO'LIQ)
    //  ───────────────────────────────────────────────────────────────────
    //  Maqsad: server (yoki tarmoq) o'chgan paytda ham kassir TO'XTAMASDAN
    //  BARCHA ishni davom ettirishi: tezkor sotuv, buyurtmaga to'lov,
    //  chegirma va qaytarish. Server qaytganda hammasi XATOSIZ sinxron bo'ladi.
    //
    //  Asosiy g'oya — "amalni navbatga yozib qo'yish va keyin qaytadan yuborish":
    //    • Har bir o'zgartiruvchi amal (sotuv/to'lov/chegirma/vozvrat) YAGONA
    //      ClientOpId (GUID) bilan lokal NAVBATGA (offline-ops.json) yoziladi.
    //    • Navbat FIFO tartibda (qanday bo'lgan bo'lsa shu tartibda) serverga
    //      qaytadan yuboriladi. Server idempotent — bir xil ClientOpId IKKI MARTA
    //      qo'llanmaydi. Shu sabab sotuv/to'lov/qarz hech qachon ikkilanmaydi.
    //
    //  Keshlar (offline'da UI ishlashi uchun):
    //    • offline-catalog.json — mahsulotlar (narx + shtrix-kod). Offline skaner.
    //    • offline-pending.json — kutilayotgan buyurtmalar (offline to'lov/chegirma).
    //
    //  Yuborib bo'lmagan amallar offline-ops-failed.json ga ko'chiriladi
    //  (jimgina yo'qolmaydi — admin keyin ko'rib chiqadi).
    //
    //  Hamma narsa %AppData%\StoreSystem papkasida (ClientConfig bilan birga).
    // ═══════════════════════════════════════════════════════════════════
    public static class OfflineStore
    {
        private static readonly object _lock = new();

        private static string Dir => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "StoreSystem");

        private static string CatalogPath => Path.Combine(Dir, "offline-catalog.json");
        private static string PendingPath => Path.Combine(Dir, "offline-pending.json");
        private static string OpsPath => Path.Combine(Dir, "offline-ops.json");
        private static string FailedPath => Path.Combine(Dir, "offline-ops-failed.json");

        private static List<ProductDto>? _catalog;
        private static List<OrderDto>? _pending;
        private static List<OfflineOp>? _ops;

        // ─────────────────────────────────────────────────────────────
        //  MAHSULOT KATALOGI (KESH) — offline skaner uchun
        // ─────────────────────────────────────────────────────────────

        public static List<ProductDto> Catalog
        {
            get { if (_catalog == null) _catalog = ReadList<ProductDto>(CatalogPath); return _catalog; }
        }

        public static bool HasCatalog => Catalog.Count > 0;

        public static DateTime? CatalogUpdatedAt
        {
            get
            {
                try { return File.Exists(CatalogPath) ? File.GetLastWriteTime(CatalogPath) : (DateTime?)null; }
                catch { return null; }
            }
        }

        /// <summary>Serverdan katalogni yuklab olib lokalga saqlaydi. Onlayn bo'lsagina ishlaydi.</summary>
        public static async Task<bool> RefreshCatalogAsync()
        {
            var (ok, products) = await ApiClient.TryGetAsync<List<ProductDto>>("api/Products", 12);
            if (!ok || products == null) return false;
            lock (_lock) { _catalog = products; WriteList(CatalogPath, products); }
            return true;
        }

        public static ProductDto? FindByBarcode(string code)
        {
            code = (code ?? "").Trim();
            if (code.Length == 0) return null;
            return Catalog.FirstOrDefault(p =>
                p.Barcodes != null && p.Barcodes.Any(b =>
                    string.Equals((b.Code ?? "").Trim(), code, StringComparison.OrdinalIgnoreCase)));
        }

        public static ProductDto? FindById(int id) => Catalog.FirstOrDefault(p => p.Id == id);

        /// <summary>Offline sotuvdan keyin keshdagi stokni kamaytiramiz (kassir to'g'ri qoldiqni ko'rsin).</summary>
        public static void ReduceLocalStock(IEnumerable<(int productId, int qty)> items)
        {
            lock (_lock)
            {
                bool changed = false;
                foreach (var (productId, qty) in items)
                {
                    var p = Catalog.FirstOrDefault(x => x.Id == productId);
                    if (p != null) { p.TotalPieces -= qty; changed = true; }
                }
                if (changed) WriteList(CatalogPath, Catalog);
            }
        }

        /// <summary>Offline vozvratdan keyin keshdagi stokni oshiramiz (mahsulot omborga qaytdi).</summary>
        public static void AddLocalStock(IEnumerable<(int productId, int qty)> items)
        {
            lock (_lock)
            {
                bool changed = false;
                foreach (var (productId, qty) in items)
                {
                    var p = Catalog.FirstOrDefault(x => x.Id == productId);
                    if (p != null) { p.TotalPieces += qty; changed = true; }
                }
                if (changed) WriteList(CatalogPath, Catalog);
            }
        }

        // ─────────────────────────────────────────────────────────────
        //  KUTILAYOTGAN BUYURTMALAR (KESH) — offline to'lov/chegirma uchun
        // ─────────────────────────────────────────────────────────────

        public static List<OrderDto> PendingOrders
        {
            get { if (_pending == null) _pending = ReadList<OrderDto>(PendingPath); return _pending; }
        }

        /// <summary>Onlayn paytda serverdan kelgan pending ro'yxatni lokalga saqlaymiz.</summary>
        public static void SavePendingOrders(List<OrderDto> orders)
        {
            lock (_lock) { _pending = orders ?? new List<OrderDto>(); WriteList(PendingPath, _pending); }
        }

        public static OrderDto? FindPendingOrder(int id) => PendingOrders.FirstOrDefault(o => o.Id == id);
        /// <summary>Offline to'langan buyurtmani keshdagi ro'yxatdan olib tashlaymiz (endi to'langan).</summary>
        public static void RemovePendingOrderLocal(int id)
        {
            lock (_lock)
            {
                var o = PendingOrders.FirstOrDefault(x => x.Id == id);
                if (o != null) { PendingOrders.Remove(o); WriteList(PendingPath, PendingOrders); }
            }
        }

        /// <summary>Offline chegirmadan keyin keshdagi buyurtmani yangilaymiz.</summary>
        public static void UpsertPendingOrderLocal(OrderDto order)
        {
            if (order == null) return;
            lock (_lock)
            {
                var idx = PendingOrders.FindIndex(x => x.Id == order.Id);
                if (idx >= 0) PendingOrders[idx] = order;
                else PendingOrders.Add(order);
                WriteList(PendingPath, PendingOrders);
            }
        }

        // ─────────────────────────────────────────────────────────────
        //  TARIX KESHI (offline vozvrat uchun — kassir o'z sotuvlarini ko'rsin)
        // ─────────────────────────────────────────────────────────────
        private static string HistoryPath => Path.Combine(Dir, "offline-history.json");
        private static List<OrderDto>? _history;

        public static List<OrderDto> History
        {
            get { if (_history == null) _history = ReadList<OrderDto>(HistoryPath); return _history; }
        }

        public static void SaveHistory(List<OrderDto> orders)
        {
            lock (_lock) { _history = orders ?? new List<OrderDto>(); WriteList(HistoryPath, _history); }
        }

        // ─────────────────────────────────────────────────────────────
        //  AMALLAR NAVBATI (umumiy FIFO)
        // ─────────────────────────────────────────────────────────────

        private static List<OfflineOp> Ops
        {
            get { if (_ops == null) _ops = ReadList<OfflineOp>(OpsPath); return _ops; }
        }

        /// <summary>Serverga yuborilishi kutilayotgan offline amallar soni.</summary>
        public static int PendingCount { get { lock (_lock) { return Ops.Count; } } }

        /// <summary>Offline amalni navbatga qo'shadi (server o'chgan paytda).</summary>
        public static void Enqueue(OfflineOp op)
        {
            lock (_lock) { Ops.Add(op); WriteList(OpsPath, Ops); }
        }

        // ─────────────────────────────────────────────────────────────
        //  SINXRON — navbatni serverga yuborish (idempotent, FIFO)
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Navbatdagi barcha offline amallarni KETMA-KET (qanday bo'lgan tartibda)
        /// serverga qaytadan yuboradi. Tartib muhim: masalan chegirma to'lovdan oldin.
        ///   • muvaffaqiyatli (yoki takroriy) — navbatdan o'chiriladi (synced++)
        ///   • server hali o'chiq bo'lsa — to'xtaydi, qolganini keyin yuboradi
        ///   • server rad etsa — "failed" ro'yxatiga ko'chadi, navbat to'silmaydi (failed++)
        /// </summary>
        public static async Task<(int synced, int failed)> PushPendingAsync()
        {
            int synced = 0, failed = 0;

            while (true)
            {
                OfflineOp? op;
                lock (_lock) { op = Ops.FirstOrDefault(); }
                if (op == null) break;

                var (ok, status, _) = await ApiClient.PostJsonAsync(op.Url, op.PayloadJson);

                if (ok)
                {
                    lock (_lock) { Ops.Remove(op); WriteList(OpsPath, Ops); }
                    synced++;
                    continue;
                }

                // Server bilan aloqa hali yo'q — to'xtaymiz (tartibni buzmaslik uchun).
                if (!ApiClient.IsOnline || status < 0) break;

                // Server javob berdi, lekin rad etdi (4xx/5xx) — bu amalni "failed" ga
                // ko'chiramiz (navbatni to'sib qolmasin, jimgina yo'qotmaymiz).
                lock (_lock)
                {
                    Ops.Remove(op);
                    WriteList(OpsPath, Ops);
                    var failedList = ReadList<OfflineOp>(FailedPath);
                    op.FailReason = $"Server rad etdi (status {status})";
                    failedList.Add(op);
                    WriteList(FailedPath, failedList);
                }
                failed++;
            }

            return (synced, failed);
        }

        public static string MachineName()
        {
            try { return Environment.MachineName; } catch { return "kassa"; }
        }

        // ─────────────────────────────────────────────────────────────
        //  YORDAMCHILAR (JSON o'qish/yozish)
        // ─────────────────────────────────────────────────────────────

        private static List<T> ReadList<T>(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    var data = JsonConvert.DeserializeObject<List<T>>(File.ReadAllText(path));
                    if (data != null) return data;
                }
            }
            catch { /* buzilgan fayl — bo'sh ro'yxat */ }
            return new List<T>();
        }

        private static void WriteList<T>(string path, List<T> list)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllText(path, JsonConvert.SerializeObject(list, Formatting.Indented));
            }
            catch { /* disk xatosi — keyingi safar qayta yoziladi */ }
        }
    }

    // ─────────────────────────────────────────────────────────────────
    //  OFFLINE AMAL (navbatga yoziladigan yozuv)
    //  Amal = serverga yuboriladigan HTTP so'rovning aniq nusxasi:
    //  Url (endpoint) + PayloadJson (tana). Tanada ClientOpId bor — server
    //  shu orqali takrordan himoyalanadi (idempotentlik).
    // ─────────────────────────────────────────────────────────────────
    public class OfflineOp
    {
        public string OperationId { get; set; } = Guid.NewGuid().ToString();
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public string Kind { get; set; } = "";        // "QuickSell" | "Pay" | "Discount" | "Return"
        public string Url { get; set; } = "";          // masalan "api/Orders/quicksell" yoki "api/Orders/12/pay"
        public string PayloadJson { get; set; } = "";   // so'rov tanasi (JSON, ClientOpId bilan)

        public double Amount { get; set; }              // ko'rsatish uchun summa
        public string Summary { get; set; } = "";       // odam o'qiy oladigan izoh
        public string? FailReason { get; set; }         // yuborib bo'lmagan bo'lsa — sababi
    }
}
