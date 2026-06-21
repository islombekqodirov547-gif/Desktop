using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace StoreSystem.Desktop
{
    public static class ApiClient
    {
        private static HttpClient _http;

        /// <summary>Joriy server manzili (masalan http://192.168.1.2:5050/).</summary>
        public static string BaseUrl { get; private set; }

        // ───────────────────────────────────────────────────────────
        //  ALOQA HOLATI (CONNECTIVITY)
        //  ─────────────────────────────────────────────────────────
        //  Server bilan aloqa bormi yoki yo'qmi — shu yerda kuzatiladi.
        //  Har bir so'rovdan keyin avtomatik yangilanadi:
        //    • server javob bersa (hatto xato status bilan ham) -> Online
        //    • ulanib bo'lmasa (timeout, "host unreachable" va h.k.) -> Offline
        //  IsOnline o'zgarganda ConnectivityChanged hodisasi chaqiriladi —
        //  shu orqali kassir oynasi "aloqa yo'q" bannerini ko'rsatadi/yashiradi.
        //  MUHIM: bu yerdagi metodlar tarmoq xatosida ENDI exception otmaydi —
        //  shuning uchun avtomatik yangilash (timer) ilovani yiqitmaydi.
        // ───────────────────────────────────────────────────────────
        private static volatile bool _isOnline = true;

        /// <summary>Server bilan aloqa bor-yo'qligi (oxirgi so'rov natijasi bo'yicha).</summary>
        public static bool IsOnline => _isOnline;

        /// <summary>IsOnline qiymati o'zgarganda chaqiriladi (true = ulandi, false = uzildi).</summary>
        public static event Action<bool>? ConnectivityChanged;

        private static void MarkOnline()
        {
            if (!_isOnline) { _isOnline = true; RaiseConnectivity(true); }
        }

        private static void MarkOffline()
        {
            if (_isOnline) { _isOnline = false; RaiseConnectivity(false); }
        }

        private static void RaiseConnectivity(bool online)
        {
            try { ConnectivityChanged?.Invoke(online); } catch { /* tinglovchi xatosi bizni qiziqtirmaydi */ }
        }

        static ApiClient()
        {
            BaseUrl = Normalize(ClientConfig.Load().ServerUrl);
            _http = Build(BaseUrl);
        }

        private static HttpClient Build(string baseUrl)
        {
            var handler = new HttpClientHandler
            {
                // LAN ichida self-signed HTTPS ishlatilsa ham xato bermasin (asosan HTTP).
                ServerCertificateCustomValidationCallback = (_, _, _, _) => true
            };
            return new HttpClient(handler)
            {
                BaseAddress = new Uri(baseUrl),
                Timeout = TimeSpan.FromSeconds(20)
            };
        }

        /// <summary>Server manzilini almashtiradi va saqlaydi.</summary>
        public static void SetBaseUrl(string url)
        {
            BaseUrl = Normalize(url);
            _http = Build(BaseUrl);
        }

        /// <summary>
        /// Foydalanuvchi kiritgan manzilni to'g'ri ko'rinishga keltiradi:
        ///  - sxema yo'q bo'lsa  -> http:// qo'shiladi
        ///  - port yo'q bo'lsa   -> :5050 qo'shiladi
        ///  - oxirida '/' bo'ladi
        /// Masalan "192.168.1.2" -> "http://192.168.1.2:5050/"
        /// </summary>
        public static string Normalize(string raw)
        {
            var s = (raw ?? "").Trim();
            if (s.Length == 0) return "http://localhost:5050/";

            if (!s.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !s.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                s = "http://" + s;

            int schemeEnd = s.IndexOf("://", StringComparison.Ordinal) + 3;
            int slash = s.IndexOf('/', schemeEnd);
            string authority = slash >= 0 ? s.Substring(schemeEnd, slash - schemeEnd) : s.Substring(schemeEnd);
            string rest = slash >= 0 ? s.Substring(slash) : "";

            if (authority.Length > 0 && !authority.Contains(":"))
                authority += ":5050";

            s = s.Substring(0, schemeEnd) + authority + rest;
            if (!s.EndsWith("/")) s += "/";
            return s;
        }

        public static async Task<T?> GetAsync<T>(string url)
        {
            try
            {
                var res = await _http.GetAsync(url);
                MarkOnline(); // server javob berdi (status qanday bo'lishidan qat'i nazar)
                if (!res.IsSuccessStatusCode) return default;
                var json = await res.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<T>(json);
            }
            catch
            {
                MarkOffline(); // ulanib bo'lmadi — exception otmaymiz (ilova yiqilmasin)
                return default;
            }
        }

        // ───────────────────────────────────────────────────────────
        //  TryGetAsync — avtomatik yangilash (polling) uchun.
        //  Qisqa timeout bilan: server uxlab qolsa yoki o'chsa, uzoq kutmasdan
        //  tez "aloqa yo'q" deb qaytaradi. ok=false bo'lsa — ma'lumotni
        //  o'zgartirmaslik kerak (eski ko'rinish saqlanadi).
        // ───────────────────────────────────────────────────────────
        public static async Task<(bool ok, T? value)> TryGetAsync<T>(string url, int timeoutSeconds = 6)
        {
            try
            {
                using var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));
                var res = await _http.GetAsync(url, cts.Token);
                MarkOnline();
                if (!res.IsSuccessStatusCode) return (false, default);
                var json = await res.Content.ReadAsStringAsync(cts.Token);
                return (true, JsonConvert.DeserializeObject<T>(json));
            }
            catch
            {
                MarkOffline();
                return (false, default);
            }
        }

        public static async Task<T?> PostAsync<T>(string url, object body)
        {
            try
            {
                var json = JsonConvert.SerializeObject(body);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var res = await _http.PostAsync(url, content);
                MarkOnline();
                if (!res.IsSuccessStatusCode) return default;
                var responseJson = await res.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<T>(responseJson);
            }
            catch
            {
                MarkOffline();
                return default;
            }
        }

        public static async Task<bool> PostVoidAsync(string url, object? body = null)
        {
            try
            {
                var json = body != null ? JsonConvert.SerializeObject(body) : "{}";
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var res = await _http.PostAsync(url, content);
                MarkOnline();
                return res.IsSuccessStatusCode;
            }
            catch
            {
                MarkOffline();
                return false;
            }
        }

        public static async Task<T?> PutAsync<T>(string url, object body)
        {
            try
            {
                var json = JsonConvert.SerializeObject(body);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var res = await _http.PutAsync(url, content);
                MarkOnline();
                if (!res.IsSuccessStatusCode) return default;
                var responseJson = await res.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<T>(responseJson);
            }
            catch
            {
                MarkOffline();
                return default;
            }
        }

        // PUT qilib, natijani batafsil qaytaradi (ok + HTTP status). Ulanib
        // bo'lmasa status = -1. Bu yordamida "server eski versiya (404)" va
        // "serverga ulanib bo'lmadi (-1)" holatlarini ajratish mumkin.
        public static async Task<(bool ok, int status, string body)> PutDetailedAsync(string url, object? body = null)
        {
            try
            {
                var json = body != null ? JsonConvert.SerializeObject(body) : "{}";
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var res = await _http.PutAsync(url, content);
                MarkOnline();
                var responseBody = await res.Content.ReadAsStringAsync();
                return (res.IsSuccessStatusCode, (int)res.StatusCode, responseBody);
            }
            catch (Exception ex)
            {
                MarkOffline();
                return (false, -1, ex.Message);
            }
        }

        // GET qilib, ham natija obyektini, ham holatni qaytaradi.
        public static async Task<(bool ok, int status, T? value)> GetDetailedAsync<T>(string url)
        {
            try
            {
                var res = await _http.GetAsync(url);
                MarkOnline();
                if (!res.IsSuccessStatusCode) return (false, (int)res.StatusCode, default);
                var json = await res.Content.ReadAsStringAsync();
                return (true, (int)res.StatusCode, JsonConvert.DeserializeObject<T>(json));
            }
            catch
            {
                MarkOffline();
                return (false, -1, default);
            }
        }

        public static async Task<bool> DeleteAsync(string url)
        {
            try
            {
                var res = await _http.DeleteAsync(url);
                MarkOnline();
                return res.IsSuccessStatusCode;
            }
            catch
            {
                MarkOffline();
                return false;
            }
        }

        public static async Task<string> PostRawAsync(string url, object body)
        {
            var json = JsonConvert.SerializeObject(body);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var res = await _http.PostAsync(url, content);
            return await res.Content.ReadAsStringAsync();
        }

        // Tayyor JSON matnni (tanani) to'g'ridan-to'g'ri POST qiladi. Offline navbatni
        // qayta yuborishda ishlatiladi — amal qanday saqlangan bo'lsa, aynan shunday yuboriladi.
        public static async Task<(bool ok, int status, string body)> PostJsonAsync(string url, string json)
        {
            try
            {
                var content = new StringContent(json ?? "{}", Encoding.UTF8, "application/json");
                var res = await _http.PostAsync(url, content);
                MarkOnline();
                var body = await res.Content.ReadAsStringAsync();
                return (res.IsSuccessStatusCode, (int)res.StatusCode, body);
            }
            catch (Exception ex)
            {
                MarkOffline();
                return (false, -1, ex.Message);
            }
        }

        // POST qilib, natijani batafsil qaytaradi: muvaffaqiyat, HTTP status va javob matni.
        public static async Task<(bool ok, int status, string body)> PostDetailedAsync(string url, object? body = null)        {
            try
            {
                var json = body != null ? JsonConvert.SerializeObject(body) : "{}";
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var res = await _http.PostAsync(url, content);
                MarkOnline();
                var responseBody = await res.Content.ReadAsStringAsync();
                return (res.IsSuccessStatusCode, (int)res.StatusCode, responseBody);
            }
            catch (Exception ex)
            {
                MarkOffline();
                return (false, -1, ex.Message);
            }
        }

        // ───────────────────────────────────────────────────────────
        //  ZAXIRA (BACKUP) uchun: fayl yuklab olish / yuklash
        // ───────────────────────────────────────────────────────────

        /// <summary>Serverdan baytlar (masalan zaxira fayli) ni yuklab oladi.</summary>
        public static async Task<byte[]?> DownloadBytesAsync(string url)
        {
            // Zaxira biroz vaqt olishi mumkin — shu so'rov uchun uzunroq kutish
            using var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromMinutes(5));
            var res = await _http.GetAsync(url, cts.Token);
            if (!res.IsSuccessStatusCode) return null;
            return await res.Content.ReadAsByteArrayAsync(cts.Token);
        }

        /// <summary>Faylni serverga (multipart/form-data) yuklaydi. Natija: muvaffaqiyat + javob matni.</summary>
        public static async Task<(bool ok, string body)> UploadFileAsync(string url, string fileName, byte[] data)
        {
            using var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromMinutes(5));
            using var content = new MultipartFormDataContent();
            var fileContent = new ByteArrayContent(data);
            fileContent.Headers.ContentType =
                new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
            content.Add(fileContent, "file", fileName);

            var res = await _http.PostAsync(url, content, cts.Token);
            var body = await res.Content.ReadAsStringAsync(cts.Token);
            return (res.IsSuccessStatusCode, body);
        }
    }
}
