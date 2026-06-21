using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace StoreSystem.Desktop
{
    /// <summary>
    /// Ustun (column) qiymatining turi — Excel'da to'g'ri formatlash uchun.
    ///  Text     — oddiy matn
    ///  Integer  — butun son (#,##0)
    ///  Money    — pul summasi (#,##0 "so'm")
    ///  Date     — sana (dd.MM.yyyy)
    ///  DateTime — sana va vaqt (dd.MM.yyyy HH:mm)
    /// </summary>
    public enum ExcelCellType { Text, Integer, Money, Date, DateTime }

    /// <summary>
    /// HECH QANDAY tashqi kutubxonasiz (NuGet'siz) haqiqiy, chiroyli formatlangan
    /// Excel (.xlsx) fayl yaratadi. .xlsx — bu aslida ZIP ichidagi XML fayllar
    /// (OpenXML / SpreadsheetML) to'plami. Shu sabab faqat .NET ichidagi
    /// System.IO.Compression yetarli — qo'shimcha paketlar talab qilinmaydi.
    ///
    /// Natija:
    ///   • Sarlavha (bo'lim nomi) — yirik, qalin
    ///   • Tagsarlavha (sana oralig'i / filtr) — kichik, kursiv
    ///   • Qalin, rangli ustun nomlari (muzlatilgan / freeze)
    ///   • Har bir katak chegarali, son/pul/sana to'g'ri formatlangan
    ///   • Pastda "JAMI" qatori (ixtiyoriy)
    ///   • Ustunlar avtomatik kenglikda
    /// </summary>
    public static class ExcelExporter
    {
        // ── Hujayra uslublari (styles.xml dagi cellXfs indekslari) ──
        private const int StyleTitle = 1;
        private const int StyleSubtitle = 2;
        private const int StyleHeader = 3;
        private const int StyleText = 4;
        private const int StyleInteger = 5;
        private const int StyleMoney = 6;
        private const int StyleDate = 7;
        private const int StyleDateTime = 8;
        private const int StyleTotalLabel = 9;
        private const int StyleTotalMoney = 10;
        private const int StyleTotalInteger = 11;

        /// <summary>
        /// Ma'lumotlarni .xlsx faylga yozadi.
        /// </summary>
        /// <param name="filePath">Saqlanadigan fayl yo'li (.xlsx)</param>
        /// <param name="sheetName">Varaq nomi (≤31 belgi)</param>
        /// <param name="title">Yuqoridagi sarlavha (masalan "Mijozlar ro'yxati")</param>
        /// <param name="subtitle">Tagsarlavha (masalan "Sana: 01.01.2026 — 20.06.2026")</param>
        /// <param name="headers">Ustun nomlari</param>
        /// <param name="columnTypes">Har bir ustun turi (headers bilan bir xil uzunlikda)</param>
        /// <param name="rows">Qatorlar (har birida ustunlar soniga teng qiymatlar)</param>
        /// <param name="totalsRow">Ixtiyoriy "JAMI" qatori (null bo'lsa chiqarilmaydi)</param>
        public static void Save(
            string filePath,
            string sheetName,
            string title,
            string subtitle,
            IReadOnlyList<string> headers,
            IReadOnlyList<ExcelCellType> columnTypes,
            IReadOnlyList<IReadOnlyList<object?>> rows,
            IReadOnlyList<object?>? totalsRow = null)
        {
            if (headers == null) throw new ArgumentNullException(nameof(headers));
            if (columnTypes == null || columnTypes.Count != headers.Count)
                throw new ArgumentException("columnTypes headers bilan bir xil uzunlikda bo'lishi kerak.");

            string sheetXml = BuildSheetXml(sheetName, title, subtitle, headers, columnTypes, rows, totalsRow);

            using var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write);
            using var zip = new ZipArchive(fs, ZipArchiveMode.Create);

            AddEntry(zip, "[Content_Types].xml", ContentTypesXml());
            AddEntry(zip, "_rels/.rels", RootRelsXml());
            AddEntry(zip, "xl/workbook.xml", WorkbookXml(SanitizeSheetName(sheetName)));
            AddEntry(zip, "xl/_rels/workbook.xml.rels", WorkbookRelsXml());
            AddEntry(zip, "xl/styles.xml", StylesXml());
            AddEntry(zip, "xl/worksheets/sheet1.xml", sheetXml);
        }

        // ────────────────────────────────────────────────────────────
        //  WORKSHEET (asosiy ma'lumotlar varag'i)
        // ────────────────────────────────────────────────────────────
        private static string BuildSheetXml(
            string sheetName, string title, string subtitle,
            IReadOnlyList<string> headers, IReadOnlyList<ExcelCellType> types,
            IReadOnlyList<IReadOnlyList<object?>> rows, IReadOnlyList<object?>? totalsRow)
        {
            int colCount = headers.Count;
            int lastCol = colCount - 1;

            // Ustun kengliklarini hisoblaymiz (belgilar soniga qarab)
            var widths = new double[colCount];
            for (int c = 0; c < colCount; c++)
            {
                double w = headers[c]?.Length ?? 0;
                foreach (var row in rows)
                {
                    if (c >= row.Count) continue;
                    string text = DisplayLength(row[c], types[c]);
                    if (text.Length > w) w = text.Length;
                }
                // Bo'sh joy + kichik "padding"; juda kichik/katta bo'lmasin
                widths[c] = Math.Min(Math.Max(w + 3, 10), 48);
            }

            var sb = new StringBuilder(4096);
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" ");
            sb.Append("xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">");

            // Sarlavha(1) + tagsarlavha(2) + ustun nomlari(3) qatorlari muzlatiladi
            sb.Append("<sheetViews><sheetView workbookViewId=\"0\">");
            sb.Append("<pane ySplit=\"3\" topLeftCell=\"A4\" activePane=\"bottomLeft\" state=\"frozen\"/>");
            sb.Append("</sheetView></sheetViews>");
            sb.Append("<sheetFormatPr defaultRowHeight=\"15\"/>");

            // Ustun kengliklari
            sb.Append("<cols>");
            for (int c = 0; c < colCount; c++)
            {
                sb.Append("<col min=\"").Append(c + 1).Append("\" max=\"").Append(c + 1)
                  .Append("\" width=\"").Append(widths[c].ToString("0.##", CultureInfo.InvariantCulture))
                  .Append("\" customWidth=\"1\"/>");
            }
            sb.Append("</cols>");

            sb.Append("<sheetData>");

            // 1-qator: sarlavha
            sb.Append("<row r=\"1\" ht=\"26\" customHeight=\"1\">");
            sb.Append(InlineCell("A1", StyleTitle, title ?? ""));
            for (int c = 1; c < colCount; c++)
                sb.Append("<c r=\"").Append(ColLetter(c)).Append("1\" s=\"").Append(StyleTitle).Append("\"/>");
            sb.Append("</row>");

            // 2-qator: tagsarlavha
            sb.Append("<row r=\"2\" ht=\"18\" customHeight=\"1\">");
            sb.Append(InlineCell("A2", StyleSubtitle, subtitle ?? ""));
            for (int c = 1; c < colCount; c++)
                sb.Append("<c r=\"").Append(ColLetter(c)).Append("2\" s=\"").Append(StyleSubtitle).Append("\"/>");
            sb.Append("</row>");

            // 3-qator: ustun nomlari (header)
            sb.Append("<row r=\"3\" ht=\"22\" customHeight=\"1\">");
            for (int c = 0; c < colCount; c++)
                sb.Append(InlineCell(ColLetter(c) + "3", StyleHeader, headers[c] ?? ""));
            sb.Append("</row>");

            // Ma'lumot qatorlari (4 dan boshlab)
            int rowNum = 4;
            foreach (var row in rows)
            {
                sb.Append("<row r=\"").Append(rowNum).Append("\">");
                for (int c = 0; c < colCount; c++)
                {
                    object? val = c < row.Count ? row[c] : null;
                    sb.Append(DataCell(ColLetter(c) + rowNum.ToString(CultureInfo.InvariantCulture), val, types[c], false));
                }
                sb.Append("</row>");
                rowNum++;
            }

            // "JAMI" qatori (ixtiyoriy)
            if (totalsRow != null && totalsRow.Count > 0)
            {
                sb.Append("<row r=\"").Append(rowNum).Append("\" ht=\"20\" customHeight=\"1\">");
                for (int c = 0; c < colCount; c++)
                {
                    object? val = c < totalsRow.Count ? totalsRow[c] : null;
                    sb.Append(DataCell(ColLetter(c) + rowNum.ToString(CultureInfo.InvariantCulture), val, types[c], true));
                }
                sb.Append("</row>");
                rowNum++;
            }

            sb.Append("</sheetData>");

            // Sarlavha va tagsarlavhani ustunlar bo'ylab birlashtiramiz
            if (colCount > 1)
            {
                string end = ColLetter(lastCol);
                sb.Append("<mergeCells count=\"2\">");
                sb.Append("<mergeCell ref=\"A1:").Append(end).Append("1\"/>");
                sb.Append("<mergeCell ref=\"A2:").Append(end).Append("2\"/>");
                sb.Append("</mergeCells>");
            }

            sb.Append("</worksheet>");
            return sb.ToString();
        }

        // Matnli (inline string) katak
        private static string InlineCell(string reference, int style, string text)
        {
            return "<c r=\"" + reference + "\" s=\"" + style + "\" t=\"inlineStr\"><is><t xml:space=\"preserve\">"
                   + XmlEscape(text) + "</t></is></c>";
        }

        // Ma'lumot katagi — turiga qarab son / pul / sana / matn
        private static string DataCell(string reference, object? value, ExcelCellType type, bool isTotal)
        {
            // Bo'sh qiymat — chegara ko'rinishi uchun bo'sh matnli katak
            if (value == null || (value is string s0 && s0.Length == 0))
            {
                int emptyStyle = isTotal
                    ? (type == ExcelCellType.Money ? StyleTotalMoney
                        : type == ExcelCellType.Integer ? StyleTotalInteger : StyleTotalLabel)
                    : (type == ExcelCellType.Money ? StyleMoney
                        : type == ExcelCellType.Integer ? StyleInteger
                        : type == ExcelCellType.Date ? StyleDate
                        : type == ExcelCellType.DateTime ? StyleDateTime : StyleText);
                return "<c r=\"" + reference + "\" s=\"" + emptyStyle + "\"/>";
            }

            switch (type)
            {
                case ExcelCellType.Money:
                    {
                        if (TryToDouble(value, out double d))
                            return NumberCell(reference, isTotal ? StyleTotalMoney : StyleMoney, d);
                        break;
                    }
                case ExcelCellType.Integer:
                    {
                        if (TryToDouble(value, out double d))
                            return NumberCell(reference, isTotal ? StyleTotalInteger : StyleInteger, d);
                        break;
                    }
                case ExcelCellType.Date:
                    {
                        if (value is DateTime dt)
                            return NumberCell(reference, StyleDate, dt.ToOADate());
                        break;
                    }
                case ExcelCellType.DateTime:
                    {
                        if (value is DateTime dt)
                            return NumberCell(reference, StyleDateTime, dt.ToOADate());
                        break;
                    }
            }

            // Matn (yoki son emas) — inline string
            int textStyle = isTotal ? StyleTotalLabel : StyleText;
            return "<c r=\"" + reference + "\" s=\"" + textStyle + "\" t=\"inlineStr\"><is><t xml:space=\"preserve\">"
                   + XmlEscape(Convert.ToString(value, CultureInfo.InvariantCulture) ?? "") + "</t></is></c>";
        }

        private static string NumberCell(string reference, int style, double value)
        {
            return "<c r=\"" + reference + "\" s=\"" + style + "\"><v>"
                   + value.ToString("R", CultureInfo.InvariantCulture) + "</v></c>";
        }

        // Katakda ko'rinadigan matn uzunligini taxminlaymiz (ustun kengligi uchun)
        private static string DisplayLength(object? value, ExcelCellType type)
        {
            if (value == null) return "";
            switch (type)
            {
                case ExcelCellType.Money:
                    return TryToDouble(value, out double m) ? m.ToString("#,##0", CultureInfo.InvariantCulture) + " so'm" : value.ToString() ?? "";
                case ExcelCellType.Integer:
                    return TryToDouble(value, out double i) ? i.ToString("#,##0", CultureInfo.InvariantCulture) : value.ToString() ?? "";
                case ExcelCellType.Date:
                    return value is DateTime d ? d.ToString("dd.MM.yyyy") : value.ToString() ?? "";
                case ExcelCellType.DateTime:
                    return value is DateTime dt ? dt.ToString("dd.MM.yyyy HH:mm") : value.ToString() ?? "";
                default:
                    return value.ToString() ?? "";
            }
        }

        private static bool TryToDouble(object value, out double result)
        {
            try
            {
                result = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                return true;
            }
            catch
            {
                result = 0;
                return false;
            }
        }

        // 0 → "A", 25 → "Z", 26 → "AA" ...
        private static string ColLetter(int index)
        {
            index++;
            var sb = new StringBuilder();
            while (index > 0)
            {
                int rem = (index - 1) % 26;
                sb.Insert(0, (char)('A' + rem));
                index = (index - 1) / 26;
            }
            return sb.ToString();
        }

        private static string XmlEscape(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            return text.Replace("&", "&amp;")
                       .Replace("<", "&lt;")
                       .Replace(">", "&gt;")
                       .Replace("\"", "&quot;")
                       .Replace("'", "&apos;");
        }

        private static string SanitizeSheetName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Hisobot";
            var cleaned = new string(name.Where(ch => ch != '[' && ch != ']' && ch != ':'
                && ch != '*' && ch != '?' && ch != '/' && ch != '\\').ToArray()).Trim();
            if (cleaned.Length == 0) cleaned = "Hisobot";
            if (cleaned.Length > 31) cleaned = cleaned.Substring(0, 31);
            return cleaned;
        }

        // ────────────────────────────────────────────────────────────
        //  OPC (paket) qismlari
        // ────────────────────────────────────────────────────────────
        private static void AddEntry(ZipArchive zip, string entryName, string content)
        {
            var entry = zip.CreateEntry(entryName, CompressionLevel.Optimal);
            using var stream = entry.Open();
            // BOM'siz UTF-8
            using var writer = new StreamWriter(stream, new UTF8Encoding(false));
            writer.Write(content);
        }

        private static string ContentTypesXml() =>
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
            "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
            "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
            "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
            "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
            "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
            "</Types>";

        private static string RootRelsXml() =>
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
            "</Relationships>";

        private static string WorkbookXml(string sheetName) =>
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" " +
            "xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
            "<sheets><sheet name=\"" + XmlEscape(sheetName) + "\" sheetId=\"1\" r:id=\"rId1\"/></sheets>" +
            "</workbook>";

        private static string WorkbookRelsXml() =>
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
            "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>" +
            "</Relationships>";

        // Uslublar: raqam formatlari, shriftlar, fon ranglari, chegaralar, cellXfs
        private static string StylesXml() =>
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
            "<numFmts count=\"4\">" +
                "<numFmt numFmtId=\"164\" formatCode=\"#,##0&quot; so&apos;m&quot;\"/>" +
                "<numFmt numFmtId=\"165\" formatCode=\"#,##0\"/>" +
                "<numFmt numFmtId=\"166\" formatCode=\"dd.mm.yyyy\"/>" +
                "<numFmt numFmtId=\"167\" formatCode=\"dd.mm.yyyy\\ hh:mm\"/>" +
            "</numFmts>" +
            "<fonts count=\"5\">" +
                "<font><sz val=\"11\"/><color rgb=\"FF1F2937\"/><name val=\"Calibri\"/></font>" +
                "<font><b/><sz val=\"11\"/><color rgb=\"FFFFFFFF\"/><name val=\"Calibri\"/></font>" +
                "<font><b/><sz val=\"16\"/><color rgb=\"FF1F4E78\"/><name val=\"Calibri\"/></font>" +
                "<font><i/><sz val=\"11\"/><color rgb=\"FF808080\"/><name val=\"Calibri\"/></font>" +
                "<font><b/><sz val=\"11\"/><color rgb=\"FF1F2937\"/><name val=\"Calibri\"/></font>" +
            "</fonts>" +
            "<fills count=\"4\">" +
                "<fill><patternFill patternType=\"none\"/></fill>" +
                "<fill><patternFill patternType=\"gray125\"/></fill>" +
                "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FF1F4E78\"/><bgColor indexed=\"64\"/></patternFill></fill>" +
                "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FFDDEBF7\"/><bgColor indexed=\"64\"/></patternFill></fill>" +
            "</fills>" +
            "<borders count=\"2\">" +
                "<border><left/><right/><top/><bottom/><diagonal/></border>" +
                "<border>" +
                    "<left style=\"thin\"><color rgb=\"FFBFBFBF\"/></left>" +
                    "<right style=\"thin\"><color rgb=\"FFBFBFBF\"/></right>" +
                    "<top style=\"thin\"><color rgb=\"FFBFBFBF\"/></top>" +
                    "<bottom style=\"thin\"><color rgb=\"FFBFBFBF\"/></bottom>" +
                    "<diagonal/>" +
                "</border>" +
            "</borders>" +
            "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
            "<cellXfs count=\"12\">" +
                // 0 default
                "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
                // 1 title
                "<xf numFmtId=\"0\" fontId=\"2\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyAlignment=\"1\"><alignment vertical=\"center\"/></xf>" +
                // 2 subtitle
                "<xf numFmtId=\"0\" fontId=\"3\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyAlignment=\"1\"><alignment vertical=\"center\"/></xf>" +
                // 3 header
                "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"2\" borderId=\"1\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"center\" vertical=\"center\" wrapText=\"1\"/></xf>" +
                // 4 text
                "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"1\" xfId=\"0\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"left\" vertical=\"center\"/></xf>" +
                // 5 integer
                "<xf numFmtId=\"165\" fontId=\"0\" fillId=\"0\" borderId=\"1\" xfId=\"0\" applyNumberFormat=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"right\" vertical=\"center\"/></xf>" +
                // 6 money
                "<xf numFmtId=\"164\" fontId=\"0\" fillId=\"0\" borderId=\"1\" xfId=\"0\" applyNumberFormat=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"right\" vertical=\"center\"/></xf>" +
                // 7 date
                "<xf numFmtId=\"166\" fontId=\"0\" fillId=\"0\" borderId=\"1\" xfId=\"0\" applyNumberFormat=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"center\" vertical=\"center\"/></xf>" +
                // 8 datetime
                "<xf numFmtId=\"167\" fontId=\"0\" fillId=\"0\" borderId=\"1\" xfId=\"0\" applyNumberFormat=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"center\" vertical=\"center\"/></xf>" +
                // 9 totals label
                "<xf numFmtId=\"0\" fontId=\"4\" fillId=\"3\" borderId=\"1\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"left\" vertical=\"center\"/></xf>" +
                // 10 totals money
                "<xf numFmtId=\"164\" fontId=\"4\" fillId=\"3\" borderId=\"1\" xfId=\"0\" applyNumberFormat=\"1\" applyFont=\"1\" applyFill=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"right\" vertical=\"center\"/></xf>" +
                // 11 totals integer
                "<xf numFmtId=\"165\" fontId=\"4\" fillId=\"3\" borderId=\"1\" xfId=\"0\" applyNumberFormat=\"1\" applyFont=\"1\" applyFill=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"right\" vertical=\"center\"/></xf>" +
            "</cellXfs>" +
            "<cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles>" +
            "</styleSheet>";
    }
}