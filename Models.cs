namespace StoreSystem.Desktop
{
    public class ProductDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Unit { get; set; } = "dona";
        public int QuantityInBlock { get; set; } = 1;
        public double BuyPriceBlock { get; set; }
        public double SellPriceBlock { get; set; }
        public double SellPricePiece { get; set; }
        public int TotalPieces { get; set; }
        public DateTime CreatedAt { get; set; }

        // Mahsulotga biriktirilgan shtrix-kodlar (bir mahsulot — ko'p kod)
        public List<BarcodeDto> Barcodes { get; set; } = new();

        // Oxirgi marta qaysi firmadan kirim qilingan (serverdan keladi).
        public string? LastSupplierName { get; set; }
        public string LastSupplierDisplay =>
            string.IsNullOrWhiteSpace(LastSupplierName) ? "—" : LastSupplierName!;

        // STOK ko'rsatkichi — mahsulot turiga qarab (blok / dona / kg) va
        // dona sonini ham aniq ko'rsatadi. Manfiy bo'lsa (buxgalter prixod
        // qilmagan / kamomad) ⚠️ bilan ajratiladi.
        public string StockDisplay
        {
            get
            {
                if (!string.IsNullOrEmpty(Unit) &&
                    Unit.Equals("kg", StringComparison.OrdinalIgnoreCase))
                    return TotalPieces == 0 ? "Tugagan"
                        : TotalPieces < 0 ? $"⚠️ {TotalPieces} kg (kamomad)"
                        : $"{TotalPieces} kg";

                int qib = QuantityInBlock > 0 ? QuantityInBlock : 1;

                // Dona mahsulot (blokga bo'linmaydi)
                if (qib <= 1)
                    return TotalPieces == 0 ? "Tugagan"
                        : TotalPieces < 0 ? $"⚠️ {TotalPieces} dona (kamomad)"
                        : $"{TotalPieces} dona";

                // Blok mahsulot
                if (TotalPieces == 0) return "Tugagan";
                if (TotalPieces < 0) return $"⚠️ {TotalPieces} dona (kamomad)";

                int blocks = TotalPieces / qib;
                int loose = TotalPieces % qib;
                if (blocks > 0 && loose > 0) return $"{blocks} blok {loose} dona  ({TotalPieces} dona)";
                if (blocks > 0) return $"{blocks} blok  ({TotalPieces} dona)";
                return $"{loose} dona";
            }
        }

        // Mahsulot qo'shilgan sana — soniyasigacha
        public string CreatedDisplay => CreatedAt == default
            ? "—"
            : CreatedAt.ToString("dd.MM.yyyy  HH:mm:ss");

        // Grid'da shtrix-kodlarni qisqa ko'rsatish
        public string BarcodeDisplay => Barcodes == null || Barcodes.Count == 0
            ? "—"
            : Barcodes.Count == 1
                ? Barcodes[0].Code
                : $"{Barcodes[0].Code}  (+{Barcodes.Count - 1})";
    }

    // Bitta shtrix-kod yozuvi
    public class BarcodeDto
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string Code { get; set; } = "";
    }

    // Mahsulot qaysi firmalardan kelgan — bitta kirim qatori (FIRMA modali uchun).
    public class ProductSupplierDto
    {
        public int PurchaseId { get; set; }
        public string SupplierName { get; set; } = "";
        public string? SupplierPhone { get; set; }
        public DateTime CreatedAt { get; set; }
        public int Quantity { get; set; }          // necha blok/birlik kelgan
        public int PiecesPerBlock { get; set; } = 1;
        public double UnitCost { get; set; }        // 1 blok/birlik xarid narxi

        public int PiecesAdded => Quantity * (PiecesPerBlock <= 0 ? 1 : PiecesPerBlock);
        public double LineTotal => Quantity * UnitCost;
        public string CreatedDisplay => CreatedAt == default
            ? "—" : CreatedAt.ToString("dd.MM.yyyy  HH:mm");

        // Miqdorni chiroyli ko'rsatish: blok bo'lsa "X blok (Y dona)", aks holda "X dona".
        public string QtyDisplay => PiecesPerBlock > 1
            ? $"{Quantity} blok ({PiecesAdded} dona)"
            : $"{Quantity} dona";
    }

    // Omborga qo'shilgan kirim yozuvi (kirim tarixi uchun)
    public class StockEntryDto
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public int QuantityAdded { get; set; }
        public double BuyPrice { get; set; }
        public string? Note { get; set; }
        public DateTime CreatedAt { get; set; }

        public string CreatedDisplay => CreatedAt.ToString("dd.MM.yyyy  HH:mm:ss");
    }

    public class ClientDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string? Phone { get; set; }
        public double DebtBalance { get; set; }

        // Ilovagacha bo'lgan (boshlang'ich) qarz eslatma sanasi (firma kabi)
        public DateTime? DebtDueDate { get; set; }
        public bool DebtReminderDone { get; set; }

        // Qarzi bor mijozlarni alohida ajratish uchun (1 so'mdan kam — qarzsiz)
        public bool HasDebt => DebtBalance > 0.5;
        public string DebtDisplay => $"{DebtBalance:N0} so'm";
        public string DueDisplay => DebtDueDate.HasValue ? DebtDueDate.Value.ToString("dd.MM.yyyy") : "—";
        public bool HasDueReminder => DebtDueDate.HasValue && HasDebt && !DebtReminderDone;
    }

    // Mijoz qarz to'lovi (tarix yozuvi)
    public class DebtPaymentDto
    {
        public int Id { get; set; }
        public int ClientId { get; set; }
        public double Amount { get; set; }
        public double RemainingAfter { get; set; }
        public DateTime PaidAt { get; set; }
        public string? Note { get; set; }

        public string AmountDisplay => $"{Amount:N0} so'm";
        public string RemainingDisplay => $"{RemainingAfter:N0} so'm";
        public string DateDisplay => PaidAt == default ? "—" : PaidAt.ToLocalTime().ToString("dd.MM.yyyy  HH:mm");
        public bool HasNote => !string.IsNullOrWhiteSpace(Note);
        public string NoteDisplay => Note ?? "";
    }

    public class UserDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = "";
        public string Username { get; set; } = "";
        public string Role { get; set; } = "";
        public bool IsActive { get; set; } = true;
        public string Password { get; set; } = "";

        public string RoleDisplay => Role switch
        {
            "Admin" => "🔑 Admin",
            "Accountant" => "📊 Buxgalter",
            "Seller" => "🛍 Sotuvchi",
            "Cashier" => "💳 Kassir",
            _ => Role
        };
    }

    public class OrderDto
    {
        public int Id { get; set; }
        public ClientDto? Client { get; set; }
        public UserDto? User { get; set; }
        public UserDto? Cashier { get; set; }
        public double TotalSum { get; set; }
        public double PaidSum { get; set; }
        public string Status { get; set; } = "";
        public string PaymentType { get; set; } = "";
        public double CashAmount { get; set; }   // aralash to'lovda naqd qism
        public double CardAmount { get; set; }   // aralash to'lovda plastik qism
        public double ReturnedSum { get; set; }  // shu chekdan jami qaytarilgan summa
        public DateTime CreatedAt { get; set; }
        public List<OrderItemDto> Items { get; set; } = new();

        public string StatusDisplay
        {
            get
            {
                string b = Status switch
                {
                    "Paid" => "✅ To'langan",
                    "Debt" => "⚠️ Qarz",
                    "Pending" => "⏳ Kutilmoqda",
                    _ => Status
                };
                // Qaytarish bo'lgan bo'lsa — chiroyli belgi qo'shamiz (kassir + admin ko'radi)
                if (ReturnedSum > 0.5)
                    b += ReturnedSum >= TotalSum - 0.5 ? "  ↩️ Qaytarilgan" : "  ↩️ Vozvrat";
                return b;
            }
        }
        public string ClientName => Client?.Name ?? "Naqd xaridor";
        public string SellerName => User?.FullName ?? "—";
        public string CashierName => Cashier?.FullName ?? "—";
        public double Debt => TotalSum - PaidSum;

        // Qaytarish (vozvrat) bilan bog'liq yordamchilar
        public bool HasReturn => ReturnedSum > 0.5;
        public bool FullyReturned => ReturnedSum >= TotalSum - 0.5 && TotalSum > 0;
        // Qaytarish tugmasi faqat to'langan/qarz cheklarda va to'liq qaytarilmagan bo'lsa faol
        public bool CanReturn => Status != "Pending" && ReturnedSum < TotalSum - 0.5;
        public string ReturnedDisplay => ReturnedSum > 0.5 ? $"{ReturnedSum:N0} so'm" : "—";

        // ── Qaytarishdan keyingi SOF (net) summalar ──
        //  Vozvrat bo'lganda asl chek o'zgarmaydi (audit), shu sabab "Mening
        //  sotuvlarim" da haqiqiy qiymatni ko'rsatish uchun sof summalarni
        //  hisoblaymiz: sof savdo = jami − qaytarilgan; sof qarz = sof − to'langan.
        public double NetTotal => System.Math.Max(0, TotalSum - ReturnedSum);
        public double NetDebt => System.Math.Max(0, NetTotal - PaidSum);
        public string NetTotalDisplay => $"{NetTotal:N0} so'm";
        public string NetDebtDisplay => $"{NetDebt:N0} so'm";
    }

    public class OrderItemDto
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public ProductDto? Product { get; set; }
        public int Quantity { get; set; }
        public double Price { get; set; }              // joriy (chegirmadan keyingi) dona narx
        public double OriginalPrice { get; set; }      // chegirmagacha asl dona narx (serverdan)
        public double Total => Quantity * Price;

        // Asl (chegirmagacha) dona narx — eski buyurtmalarda OriginalPrice 0 bo'lsa Price ga teng.
        public double EffectiveOriginalPrice => OriginalPrice > 0.5 ? OriginalPrice : Price;

        // Blok ichidagi dona soni (kamida 1). Blokli mahsulot bo'lsa > 1.
        public int PiecesPerBlock =>
            Product != null && Product.QuantityInBlock > 1 ? Product.QuantityInBlock : 1;
        public bool IsBlockProduct => PiecesPerBlock > 1;

        // 1 blokning asl narxi (chegirma dialogida ko'rsatish uchun).
        public double OriginalBlockPrice => EffectiveOriginalPrice * PiecesPerBlock;

        // ── Chegirma (skidka) ko'rsatkichlari ──
        public bool HasDiscount => EffectiveOriginalPrice - Price > 0.5;
        public double LineDiscount => System.Math.Max(0, EffectiveOriginalPrice - Price) * Quantity;
        public double DiscountPercent => EffectiveOriginalPrice > 0.5
            ? (EffectiveOriginalPrice - Price) / EffectiveOriginalPrice * 100.0
            : 0;

        // Grid'da ko'rsatish uchun
        public string DiscountBadge => HasDiscount ? $"−{DiscountPercent:0.#}%" : "—";
        public string OriginalPriceDisplay => HasDiscount ? $"{EffectiveOriginalPrice:N0}" : "—";

        // Miqdorni chiroyli ko'rsatish: blok/dona (kg bo'lsa kg).
        public string QtyDisplay
        {
            get
            {
                string unit = Product?.Unit ?? "dona";
                if (!string.IsNullOrEmpty(unit) &&
                    unit.Equals("kg", System.StringComparison.OrdinalIgnoreCase))
                    return $"{Quantity} kg";

                int qib = PiecesPerBlock;
                if (qib <= 1) return $"{Quantity} dona";

                int blocks = Quantity / qib;
                int loose = Quantity % qib;
                if (blocks > 0 && loose > 0) return $"{blocks} blok {loose} dona ({Quantity} dona)";
                if (blocks > 0) return $"{blocks} blok ({Quantity} dona)";
                return $"{loose} dona";
            }
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  VOZVRAT (QAYTARISH) DTO'lari
    // ═══════════════════════════════════════════════════════════

    // Serverdan kelgan: chek bo'yicha qaytarish mumkin bo'lgan qatorlar
    public class ReturnableOrderDto
    {
        public int OrderId { get; set; }
        public int? ClientId { get; set; }
        public string ClientName { get; set; } = "";
        public double ClientDebt { get; set; }
        public string PaymentType { get; set; } = "";
        public double TotalSum { get; set; }
        public double PaidSum { get; set; }
        public double ReturnedSum { get; set; }
        public double OrderDebtRemaining { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<ReturnableLineDto> Lines { get; set; } = new();
    }

    public class ReturnableLineDto
    {
        public int OrderItemId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public string Unit { get; set; } = "dona";
        public double Price { get; set; }
        public int Purchased { get; set; }
        public int AlreadyReturned { get; set; }
        public int Returnable { get; set; }

        public string PriceDisplay => $"{Price:N0} so'm";
    }

    // Yaratilgan qaytarish (server javobi) — chek chiqarish uchun
    public class ReturnDto
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int? ClientId { get; set; }
        public ClientDto? Client { get; set; }
        public UserDto? Cashier { get; set; }
        public double TotalSum { get; set; }
        public double CashRefund { get; set; }
        public double CardRefund { get; set; }
        public double DebtReduced { get; set; }
        public string RefundType { get; set; } = "Cash";
        public string? Reason { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<ReturnItemDto> Items { get; set; } = new();

        public string ClientName => Client?.Name ?? "Naqd xaridor";
        public string CashierName => Cashier?.FullName ?? "—";
    }

    public class ReturnItemDto
    {
        public int Id { get; set; }
        public int OrderItemId { get; set; }
        public int ProductId { get; set; }
        public ProductDto? Product { get; set; }
        public int Quantity { get; set; }
        public double Price { get; set; }
        public double Total => Quantity * Price;
        public string ProductName => Product?.Name ?? $"#{ProductId}";
    }

    public class StatsDto
    {
        public double TotalRevenue { get; set; }
        public double TotalCost { get; set; }
        public double Profit { get; set; }
        public double CashTotal { get; set; }
        public double CardTotal { get; set; }
        public int OrderCount { get; set; }
        public double DebtTotal { get; set; }
        public double ReturnTotal { get; set; }   // shu davrda qaytarilgan jami summa
    }

    // Kassir uchun savatdagi mahsulot
    public class CartItem
    {
        public OrderDto Order { get; set; } = null!;
        public bool IsSelected { get; set; }
    }

    // Kassir "Tezkor sotuv" (skaner) savatidagi qator
    public class ScanCartLine : System.ComponentModel.INotifyPropertyChanged
    {
        public ProductDto Product { get; set; } = null!;

        private int _quantity = 1;
        public int Quantity
        {
            get => _quantity;
            set
            {
                _quantity = value;
                OnChanged(nameof(Quantity));
                OnChanged(nameof(LineTotal));
            }
        }

        public string Name => Product.Name;
        public double UnitPrice => Product.SellPricePiece;   // dona sotish narxi
        public double LineTotal => Quantity * UnitPrice;
        public int MaxStock => Product.TotalPieces;

        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
        private void OnChanged(string name) =>
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(name));
    }

    // ═══════════════════════════════════════════════════════════
    //  OLUV (KIRIM) MODULI DTO'lari
    // ═══════════════════════════════════════════════════════════

    // Yetkazib beruvchi (firma)
    public class SupplierDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string? Phone { get; set; }
        public string? Note { get; set; }
        public double DebtBalance { get; set; }

        // Ilovagacha bo'lgan (boshlang'ich) qarz eslatma sanasi
        public DateTime? DebtDueDate { get; set; }
        public bool DebtReminderDone { get; set; }

        public bool HasDebt => DebtBalance > 0.5;
        public string DebtDisplay => $"{DebtBalance:N0} so'm";
        public string PhoneDisplay => string.IsNullOrWhiteSpace(Phone) ? "—" : Phone!;
        public string NoteDisplay => string.IsNullOrWhiteSpace(Note) ? "—" : Note!;
        public string DueDisplay => DebtDueDate.HasValue ? DebtDueDate.Value.ToString("dd.MM.yyyy") : "—";
        public bool HasDueReminder => DebtDueDate.HasValue && HasDebt && !DebtReminderDone;
    }

    // Umumiy sozlama (kalit/qiymat) — masalan o'chirish paroli
    public class SettingDto
    {
        public string Key { get; set; } = "";
        public string Value { get; set; } = "";
    }

    // Avtomatik mahsulot kodi javobi (api/Products/next-code)
    public class NextCodeDto
    {
        public string Code { get; set; } = "";
    }

    // Kirimdagi bitta mahsulot qatori
    public class PurchaseItemDto
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public ProductDto? Product { get; set; }
        public int Quantity { get; set; }
        public int PiecesPerBlock { get; set; } = 1;
        public double UnitCost { get; set; }

        public string ProductName => Product?.Name ?? $"#{ProductId}";
        public int PiecesAdded => Quantity * (PiecesPerBlock <= 0 ? 1 : PiecesPerBlock);
        public double LineTotal => Quantity * UnitCost;
        public string UnitCostDisplay => $"{UnitCost:N0}";
        public string LineTotalDisplay => $"{LineTotal:N0} so'm";
        public string QtyDisplay => PiecesPerBlock > 1
            ? $"{Quantity} blok ({PiecesAdded} dona)"
            : $"{Quantity} dona";
    }

    // Kirim (xarid)
    public class PurchaseDto
    {
        public int Id { get; set; }
        public int SupplierId { get; set; }
        public SupplierDto? Supplier { get; set; }
        public double TotalSum { get; set; }
        public double PaidSum { get; set; }
        public string Status { get; set; } = "";
        public DateTime? DueDate { get; set; }
        public bool ReminderDone { get; set; }
        public string? Note { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<PurchaseItemDto> Items { get; set; } = new();

        public double Debt => TotalSum - PaidSum;
        public bool HasDebt => Debt > 0.5;
        public string SupplierName => Supplier?.Name ?? "—";
        public string TotalDisplay => $"{TotalSum:N0} so'm";
        public string PaidDisplay => $"{PaidSum:N0} so'm";
        public string DebtDisplay => $"{Debt:N0} so'm";
        public int ItemCount => Items?.Count ?? 0;
        public string ItemCountDisplay => $"{ItemCount} xil";
        public string NoteDisplay => string.IsNullOrWhiteSpace(Note) ? "—" : Note!;

        public string StatusDisplay => Status switch
        {
            "Paid" => "✅ To'langan",
            "Partial" => "⚠️ Qisman",
            "Debt" => "🔴 Qarz",
            _ => Status
        };
        public string CreatedDisplay => CreatedAt == default
            ? "—" : CreatedAt.ToLocalTime().ToString("dd.MM.yyyy  HH:mm");
        public string DueDisplay => DueDate.HasValue
            ? DueDate.Value.ToString("dd.MM.yyyy") : "—";
    }

    // Firmaga qilingan to'lov (tarix yozuvi)
    public class SupplierPaymentDto
    {
        public int Id { get; set; }
        public int SupplierId { get; set; }
        public double Amount { get; set; }
        public double RemainingAfter { get; set; }
        public DateTime PaidAt { get; set; }
        public string? Note { get; set; }

        public string AmountDisplay => $"{Amount:N0} so'm";
        public string RemainingDisplay => $"{RemainingAfter:N0} so'm";
        public string DateDisplay => PaidAt == default
            ? "—" : PaidAt.ToLocalTime().ToString("dd.MM.yyyy  HH:mm");
        public bool HasNote => !string.IsNullOrWhiteSpace(Note);
        public string NoteDisplay => Note ?? "";
    }
}