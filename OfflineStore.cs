using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace StoreSystem.Desktop
{
    // ═══════════════════════════════════════════════════════════════════
    //  OFFLINE KASSA — LOKAL XOTIRA VA SINXRON
    //  ───────────────────────────────────────────────────────────────────
    //  Maqsad: server (yoki tarmoq) o'chgan paytda ham kassir TO'XTAMASDAN
    //  naqd sotishda davom etishi. Buning uchun:
    //
    //    1) MAHSULOT KATALOGI KESHI (offline-catalog.json)
    //       Server yoniq paytda mahsulotlar (narx + shtrix-kodlar bilan)
    //       lokalga yuklab olinadi. Server o'chsa — kassir shu keshdan
    //       mahsulotni topadi va skaner qilib sotaveradi.
    //
    //    2) OFFLINE SOTUVLAR NAVBATI (offline-sales.json)
    //       Server o'chgan paytdagi har bir sotuv YAGONA ClientOpId (GUID)
    //       bilan navbatga yoziladi. Server qaytganda navbat avtomatik
    //       serverga yuboriladi (idempotent — bir marta qo'llanadi).
    //
    //    3) YUBORIB BO'LMAGAN SOTUVLAR (offline-sales-failed.json)
    //       Agar biron sotuv serverda rad etilsa (masalan mahsulot o'chirilgan),
    //       u navbatni to'sib qolmasligi uchun "failed" ro'yxatiga ko'chiriladi —
    //       hech narsa jimgina yo'qolmaydi, admin keyin ko'rib chiqadi.
    //
    //  Hamma ma'lumot %AppData%\StoreSystem papkasida (ClientConfig bilan birga).
    // ═══════════════════════════════════════════════════════════════════
    public static class OfflineStore
    {
        private static readonly object _lock = new();

        private static string Dir => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "StoreSystem");

        private static string CatalogPath => Path.Combine(Dir, "offline-catalog.json");
        private static string QueuePath => Path.Combine(Dir, "offline-sales.json");
        private static string FailedPath => Path.Combine(Dir, "offline-sales-failed.json");

        private static List<ProductDto>? _catalog;
        private static List<OfflineSale>? _queue;

        // ─────────────────────────────────────────────────────────────
        //  MAHSULOT KATALOGI (KESH)
        // ─────────────────────────────────────────────────────────────

        /// <summary>Keshdagi mahsulotlar (lazy — birinchi murojaatda diskdan o'qiladi).</summary>
        public static List<ProductDto> Catalog
        {
            get
            {
                if (_catalog == null) _catalog = ReadList<ProductDto>(CatalogPath);
                return _catalog;
            }
        }

        /// <summary>Keshda biror mahsulot bormi (offline sotish mumkinmi).</summary>
        public static bool HasCatalog => Catalog.Count > 0;

        /// <summary>Katalog oxirgi marta qachon yangilangani (fayl vaqti bo'yicha).</summary>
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
            if (!ok || products == null) return false;  // server o'chiq — eski kesh saqlanadi

            lock (_lock)
            {
                _catalog = products;
                WriteList(CatalogPath, products);
            }
            return true;
        }

        /// <summary>Shtrix-kod bo'yicha keshdan mahsulot topadi (offline skaner uchun).</summary>
        public static ProductDto? FindByBarcode(string code)
        {
            code = (code ?? "").Trim();
            if (code.Length == 0) return null;
            return Catalog.FirstOrDefault(p =>
                p.Barcodes != null && p.Barcodes.Any(b =>
                    string.Equals((b.Code ?? "").Trim(), code, StringComparison.OrdinalIgnoreCase)));
        }

        /// <summary>Id bo'yicha keshdan mahsulot topadi.</summary>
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

        // ─────────────────────────────────────────────────────────────
        //  OFFLINE SOTUVLAR NAVBATI
        // ─────────────────────────────────────────────────────────────

        private static List<OfflineSale> Queue
        {
            get
            {
                if (_queue == null) _queue = ReadList<OfflineSale>(QueuePath);
                return _queue;
            }
        }

        /// <summary>Serverga yuborilishi kutilayotgan offline sotuvlar soni.</summary>
        public static int PendingCount
        {
            get { lock (_lock) { return Queue.Count; } }
        }

        /// <summary>Offline sotuvni navbatga qo'shadi (server o'chgan paytda).</summary>
        public static void Enqueue(OfflineSale sale)
        {
            lock (_lock)
            {
                Queue.Add(sale);
                WriteList(QueuePath, Queue);
            }
        }

        // ─────────────────────────────────────────────────────────────
        //  SINXRON — navbatni serverga yuborish (idempotent)
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Navbatdagi barcha offline sotuvlarni serverga yuboradi.
        ///   • muvaffaqiyatli (yoki takroriy) — navbatdan o'chiriladi (synced++)
        ///   • server hali o'chiq bo'lsa — to'xtaydi, qolganini keyingi safar yuboradi
        ///   • server rad etsa (mahsulot o'chirilgan v.h.) — "failed" ro'yxatiga ko'chadi (failed++)
        /// </summary>
        public static async Task<(int synced, int failed)> PushPendingAsync()
        {
            int synced = 0, failed = 0;
            string device = SafeMachineName();

            while (true)
            {
                OfflineSale? sale;
                lock (_lock) { sale = Queue.FirstOrDefault(); }
                if (sale == null) break;

                var body = new
                {
                    CashierId = sale.CashierId,
                    PaymentType = sale.PaymentType,
                    CashAmount = sale.CashAmount,
                    CardAmount = sale.CardAmount,
                    ClientOpId = sale.OperationId,
                    SoldAt = sale.SoldAt,
                    Offline = true,
                    Device = device,
                    Items = sale.Items.Select(i => new
                    {
                        ProductId = i.ProductId,
                        Quantity = i.Quantity,
                        Price = i.Price
                    }).ToList()
                };

                var (ok, status, _) = await ApiClient.PostDetailedAsync("api/Orders/quicksell", body);

                if (ok)
                {
                    // Qabul qilindi (yoki allaqachon qo'llangan) — navbatdan olib tashlaymiz.
                    lock (_lock) { Queue.Remove(sale); WriteList(QueuePath, Queue); }
                    synced++;
                    continue;
                }

                // Server bilan aloqa hali yo'q — to'xtaymiz, qolgani keyin yuboriladi.
                if (!ApiClient.IsOnline || status < 0) break;

                // Server javob berdi, lekin rad etdi (4xx/5xx) — bu sotuv navbatni
                // to'sib qolmasligi uchun "failed" ga ko'chiramiz (jimgina yo'qotmaymiz).
                lock (_lock)
                {
                    Queue.Remove(sale);
                    WriteList(QueuePath, Queue);
                    var failedList = ReadList<OfflineSale>(FailedPath);
                    sale.FailReason = $"Server rad etdi (status {status})";
                    failedList.Add(sale);
                    WriteList(FailedPath, failedList);
                }
                failed++;
            }

            return (synced, failed);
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

        private static string SafeMachineName()
        {
            try { return Environment.MachineName; } catch { return "kassa"; }
        }
    }

    // ─────────────────────────────────────────────────────────────────
    //  OFFLINE SOTUV (navbatga yoziladigan yozuv)
    // ─────────────────────────────────────────────────────────────────
    public class OfflineSale
    {
        // Yagona identifikator — server idempotentligi uchun (bir marta qo'llanadi).
        public string OperationId { get; set; } = Guid.NewGuid().ToString();

        // Sotuv lokal kompyuterda bo'lib o'tgan vaqt (hisobotlar to'g'ri bo'lishi uchun).
        public DateTime SoldAt { get; set; } = DateTime.Now;

        public int CashierId { get; set; }
        public string PaymentType { get; set; } = "Cash";
        public double CashAmount { get; set; }
        public double CardAmount { get; set; }
        public List<OfflineSaleItem> Items { get; set; } = new();

        // Yuborib bo'lmagan bo'lsa — sababi (audit uchun)
        public string? FailReason { get; set; }

        [JsonIgnore]
        public double Total => Items.Sum(i => i.Quantity * i.Price);
    }

    public class OfflineSaleItem
    {
        public int ProductId { get; set; }
        public string Name { get; set; } = "";
        public int Quantity { get; set; }
        public double Price { get; set; }
    }
}
