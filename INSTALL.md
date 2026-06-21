# JESKO Desktop (admin / kassir / buxgalter) — o'rnatish

Bu ilova **self-contained** qilib paketlanadi — boshqa kompyuterga .NET o'rnatish **kerak emas**.

## 1. Setup yasash (dasturchi kompyuterida)
Kerak: **.NET 8 SDK** va **Inno Setup**.
1. `installer\publish.bat` ni ishga tushiring → `installer\publish\` hosil bo'ladi.
2. `installer\StoreDesktop.iss` ni Inno Setup'da oching → **Compile (F9)**.
3. `installer\Output\JESKO-Desktop-Setup.exe` hosil bo'ladi.

## 2. O'rnatish (admin/kassir/buxgalter kompyuterida)
1. `JESKO-Desktop-Setup.exe` ni ishga tushiring.
2. Ish stolida **JESKO Desktop** yorlig'i paydo bo'ladi.

## 3. Server manzilini ko'rsatish (eng muhim qadam)
1. Ilovani oching → Login oynasi.
2. Yuqori o'ngdagi **🖧 Server** tugmasini bosing.
3. Server o'rnatilgan kompyuter manzilini yozing — faqat IP ham bo'ladi,
   masalan `192.168.1.2` (port avtomatik 5050 bo'ladi).
4. **Tekshirish** tugmasi bilan aloqani sinab ko'ring (yashil ✅ chiqsa — tayyor).
5. **Saqlash** bosing. Foydalanuvchilar ro'yxati serverdan yuklanadi.

> Manzil bir marta saqlanadi va keyingi safar eslab qolinadi
> (`%AppData%\StoreSystem\client-config.json`).

## 4. Birinchi kirish
Yangi serverda standart admin: **login: `admin`**, **parol: `admin123`**.

## Muammolar
- "Server bilan aloqa yo'q": server kompyuterida **"J"** ikonka ishlayotganini,
  ikkala qurilma **bitta WiFi**da ekanini va IP to'g'ri kiritilganini tekshiring.
- Server IP'sini bilish: server PC da "J" ikonka → Sozlamalar → IP manzillar ro'yxati.
