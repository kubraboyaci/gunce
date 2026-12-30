// Widget'ın ekranla ilgisi olmayan kısmı: veriler, Türkçe cümle okuma, takvim (iCal) okuma, asistanın cümlesi.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Asistan
{
    public class Is
    {
        public string id { get; set; }
        public string baslik { get; set; }
        public string tarih { get; set; }   // yyyy-MM-dd
        public string saat { get; set; }    // HH:mm ya da boş
        public string bitis { get; set; }   // HH:mm ya da boş
        public string tekrar { get; set; }  // boş, ya da haftanın günleri: "1,2,3,4,5" (pazartesi=1, pazar=7)
        public string yapildi { get; set; } // tekrar etmeyen iş için bitirildiği gün
        public List<string> yapilanGunler { get; set; } // tekrar eden iş için
        public Is() { id = Guid.NewGuid().ToString("N").Substring(0, 8); baslik = tarih = saat = bitis = tekrar = yapildi = ""; yapilanGunler = new List<string>(); }
    }

    public class Hedef
    {
        public string id { get; set; }
        public string baslik { get; set; }
        public int hedef { get; set; }
        public int simdi { get; set; }
        public string sonTarih { get; set; }
        public Hedef() { id = Guid.NewGuid().ToString("N").Substring(0, 8); baslik = sonTarih = ""; hedef = 1; }
    }

    public class Veri
    {
        public List<Is> isler { get; set; }
        public List<Hedef> hedefler { get; set; }
        public Veri() { isler = new List<Is>(); hedefler = new List<Hedef>(); }
    }

    public class TakvimKaydi { public string ad { get; set; } public string gizliAdres { get; set; } }

    public class Ayar
    {
        public double sol { get; set; }
        public double ust { get; set; }
        public bool konumVar { get; set; }
        public int hatirlatmaDakika { get; set; }
        public List<TakvimKaydi> takvimler { get; set; }
        public Ayar() { hatirlatmaDakika = 10; takvimler = new List<TakvimKaydi>(); }
    }

    public class Etkinlik
    {
        public string Ad; public DateTime Bas; public DateTime Son; public bool TumGun;
    }

    // Ekranda bir satır: takvimden ya da iş listesinden.
    public class Satir
    {
        public string Anahtar; public string Baslik; public DateTime Gun;
        public DateTime? Bas; public DateTime? Son;
        public Is Is; public bool Yapildi; public int Gecikme; public bool TumGun;
        public bool Takvim { get { return Is == null; } }
    }

    public static class Json
    {
        public static T Oku<T>(string s)
        {
            return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<T>(s);
        }
        public static string Yaz(object o)
        {
            string ham = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(o);
            var sb = new StringBuilder(); int d = 0; bool tirnak = false;
            for (int i = 0; i < ham.Length; i++)
            {
                char c = ham[i];
                if (tirnak) { sb.Append(c); if (c == '\\') sb.Append(ham[++i]); else if (c == '"') tirnak = false; continue; }
                if (c == '"') { tirnak = true; sb.Append(c); }
                else if (c == '{' || c == '[')
                {
                    char k = c == '{' ? '}' : ']';
                    if (i + 1 < ham.Length && ham[i + 1] == k) { sb.Append(c).Append(k); i++; }
                    else { d++; sb.Append(c).Append("\r\n").Append(' ', d * 2); }
                }
                else if (c == '}' || c == ']') { d--; sb.Append("\r\n").Append(' ', d * 2).Append(c); }
                else if (c == ',') sb.Append(",\r\n").Append(' ', d * 2);
                else if (c == ':') sb.Append(": ");
                else sb.Append(c);
            }
            return sb.ToString();
        }
    }

    // Dosyayı yarım yazmaz: önce geçici dosya, sonra yer değiştirme. Eskisi .yedek olarak kalır.
    public static class Dosya
    {
        public static void Yaz(string yol, string icerik)
        {
            string gecici = yol + ".gecici";
            File.WriteAllText(gecici, icerik, new UTF8Encoding(false));
            if (File.Exists(yol)) File.Replace(gecici, yol, yol + ".yedek"); else File.Move(gecici, yol);
        }
        public static T Oku<T>(string yol) where T : class, new()
        {
            if (!File.Exists(yol)) return new T();
            try { return Json.Oku<T>(File.ReadAllText(yol, Encoding.UTF8)) ?? new T(); }
            catch (IOException) { throw; }
            catch (Exception)
            {
                // Bozuk dosyanın üstüne yazma: kenara kopyala, yedekten devam et.
                File.Copy(yol, yol + ".bozuk-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"), true);
                try { return Json.Oku<T>(File.ReadAllText(yol + ".yedek", Encoding.UTF8)) ?? new T(); }
                catch (Exception) { return new T(); }
            }
        }
    }

    public static class Dil
    {
        public static readonly CultureInfo Tr = new CultureInfo("tr-TR");
        public static string Gun(DateTime d) { return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
        public static string Saat(DateTime d) { return d.ToString("HH:mm", CultureInfo.InvariantCulture); }
        public static DateTime? GunOku(string s)
        {
            DateTime d;
            if (DateTime.TryParseExact(s ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return d;
            return null;
        }
        public static TimeSpan? SaatOku(string s)
        {
            TimeSpan t;
            if (TimeSpan.TryParseExact(s ?? "", "hh\\:mm", CultureInfo.InvariantCulture, out t)) return t;
            return null;
        }
        public static int HaftaGunu(DateTime d) { return d.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)d.DayOfWeek; }

        // 14:00'te, 09:30'da, 16:20'de
        public static string SaatEkli(DateTime d)
        {
            int n = d.Minute == 0 ? d.Hour : d.Minute;
            string[] bir = { "da", "de", "de", "te", "te", "te", "da", "de", "de", "da" };
            string[] on = { "da", "da", "de", "da", "ta", "de" };
            string ek = n % 10 != 0 ? bir[n % 10] : on[n / 10];
            return Saat(d) + "'" + ek;
        }
        public static string Buyut(string s) { return s.Length == 0 ? s : s.Substring(0, 1).ToUpper(Tr) + s.Substring(1); }
        public static string GunAdi(DateTime d, DateTime bugun)
        {
            int f = (d.Date - bugun.Date).Days;
            if (f == 0) return "Bugün";
            if (f == 1) return "Yarın";
            if (f > 1 && f < 7) return Buyut(d.ToString("dddd", Tr));
            return d.ToString(d.Year == bugun.Year ? "d MMMM" : "d MMMM yyyy", Tr);
        }
        public static string TekrarAdi(string t)
        {
            if (string.IsNullOrEmpty(t)) return "";
            if (t == "1,2,3,4,5,6,7") return "Her gün";
            if (t == "1,2,3,4,5") return "Hafta içi her gün";
            string[] ad = { "", "pazartesi", "salı", "çarşamba", "perşembe", "cuma", "cumartesi", "pazar" };
            return "Her " + string.Join(", ", t.Split(',').Select(x => ad[int.Parse(x)]).ToArray());
        }
        public static string Sure(TimeSpan t)
        {
            int dk = Math.Max(1, (int)Math.Ceiling(t.TotalMinutes));
            if (dk < 60) return dk + " dakika";
            return dk % 60 == 0 ? dk / 60 + " saat" : dk / 60 + " saat " + dk % 60 + " dakika";
        }
    }

    // "yarın 15:00 diş hekimi" gibi bir cümleyi tarihe, saate ve başlığa ayırır.
    public static class Okuyucu
    {
        const string Aylar = "ocak|şubat|mart|nisan|mayıs|haziran|temmuz|ağustos|eylül|ekim|kasım|aralık";
        const string Gunler = "pazartesi|salı|çarşamba|perşembe|cumartesi|cuma|pazar";
        const string B = @"(?<![\p{L}\d:.,/])";
        const string S = @"(?![\p{L}\d])";
        const string Ek = @"(?:['’]?(?:de|da|te|ta|ye|ya|e|a|i|ı|u|ü|den|dan|ten|tan))?";

        class Metin
        {
            public string Asil; public string Kucuk;
            public Metin(string s) { Asil = s; Kucuk = s.ToLower(Dil.Tr); }
            public Match Bul(string desen) { return Regex.Match(Kucuk, desen, RegexOptions.CultureInvariant); }
            public void Sil(Match m)
            {
                Asil = Asil.Remove(m.Index, m.Length).Insert(m.Index, " ");
                Kucuk = Kucuk.Remove(m.Index, m.Length).Insert(m.Index, " ");
            }
        }

        static int GunNo(string s) { return Array.IndexOf(new[] { "", "pazartesi", "salı", "çarşamba", "perşembe", "cuma", "cumartesi", "pazar" }, s); }

        static DateTime SonrakiGun(DateTime bugun, int no)
        {
            int f = (no - Dil.HaftaGunu(bugun) + 7) % 7;
            return bugun.AddDays(f);
        }

        static DateTime? Tarih(int y, int a, int g)
        {
            try { return new DateTime(y, a, g); } catch (ArgumentException) { return null; }
        }

        static DateTime? TarihBul(Metin m, DateTime bugun)
        {
            Match x = m.Bul(B + @"(\d{1,2})\s+(" + Aylar + @")(?:\s+(20\d{2}))?" + Ek + S + @"(?:\s+kadar" + S + ")?");
            if (x.Success)
            {
                int ay = Array.IndexOf(Aylar.Split('|'), x.Groups[2].Value) + 1;
                int yil = x.Groups[3].Success ? int.Parse(x.Groups[3].Value) : bugun.Year;
                DateTime? d = Tarih(yil, ay, int.Parse(x.Groups[1].Value));
                if (d.HasValue && !x.Groups[3].Success && d.Value < bugun) d = Tarih(yil + 1, ay, int.Parse(x.Groups[1].Value));
                if (d.HasValue) { m.Sil(x); return d; }
            }
            x = m.Bul(B + @"(\d{1,2})[./](\d{1,2})(?:[./](20\d{2}|\d{2}))?" + Ek + S + @"(?:\s+kadar" + S + ")?");
            if (x.Success && !Regex.IsMatch(m.Kucuk.Substring(0, x.Index), @"saat\s*$"))
            {
                int yil = x.Groups[3].Success ? int.Parse(x.Groups[3].Value) : bugun.Year; if (yil < 100) yil += 2000;
                DateTime? d = Tarih(yil, int.Parse(x.Groups[2].Value), int.Parse(x.Groups[1].Value));
                if (d.HasValue && !x.Groups[3].Success && d.Value < bugun) d = Tarih(yil + 1, d.Value.Month, d.Value.Day);
                if (d.HasValue) { m.Sil(x); return d; }
            }
            x = m.Bul(B + @"(yıl|sene|ay|hafta)\s+sonuna(?:\s+kadar)?" + S);
            if (x.Success)
            {
                string t = x.Groups[1].Value; m.Sil(x);
                if (t == "ay") return new DateTime(bugun.Year, bugun.Month, 1).AddMonths(1).AddDays(-1);
                if (t == "hafta") return SonrakiGun(bugun, 7);
                return new DateTime(bugun.Year, 12, 31);
            }
            x = m.Bul(B + @"(\d{1,3})\s+(gün|hafta|ay)\s+(?:sonra(?:ya)?|içinde)(?:\s+kadar)?" + S);
            if (x.Success)
            {
                int n = int.Parse(x.Groups[1].Value); m.Sil(x);
                return x.Groups[2].Value == "gün" ? bugun.AddDays(n) : x.Groups[2].Value == "hafta" ? bugun.AddDays(7 * n) : bugun.AddMonths(n);
            }
            x = m.Bul(B + @"(?:öbür gün|ertesi gün)" + S); if (x.Success) { m.Sil(x); return bugun.AddDays(2); }
            x = m.Bul(B + @"yarın(?:a|dan)?(?:\s+kadar)?" + S); if (x.Success) { m.Sil(x); return bugun.AddDays(1); }
            x = m.Bul(B + @"bugün(?:e)?(?:\s+kadar)?" + S); if (x.Success) { m.Sil(x); return bugun; }
            x = m.Bul(B + @"haftaya\s+(" + Gunler + @")(?:\s+günü)?" + S);
            if (x.Success)
            {
                DateTime hafta = bugun.AddDays(8 - Dil.HaftaGunu(bugun));
                DateTime d = hafta.AddDays(GunNo(x.Groups[1].Value) - 1); m.Sil(x); return d;
            }
            x = m.Bul(B + @"haftaya" + S); if (x.Success) { m.Sil(x); return bugun.AddDays(7); }
            // "pazar alışverişi" gün değildir; "cuma namazı" hem gündür hem başlıkta kalır.
            x = m.Bul(B + "(" + Gunler + @")(?:\s+günü(?:ne)?|ye|ya|a)?(?:\s+kadar)?" + S + @"(?!\s+(?:alışveriş|yeri|araştırma|tezg|çanta|payı))");
            if (x.Success)
            {
                DateTime d = SonrakiGun(bugun, GunNo(x.Groups[1].Value));
                if (!Regex.IsMatch(m.Kucuk.Substring(x.Index + x.Length), @"^\s+(namaz|hutbe|pazar)")) m.Sil(x);
                return d;
            }
            return null;
        }

        static bool SaatYap(int s, int d, string vakit, out TimeSpan t)
        {
            t = TimeSpan.Zero;
            if (s > 23 || d > 59) return false;
            if (s <= 12)
            {
                if (vakit == "akşam" && s < 12) s += 12;
                else if ((vakit == "öğlen" || vakit == "öğleden sonra") && s < 10) s += 12;
                else if (vakit == "gece") { if (s == 12) s = 0; else if (s >= 8) s += 12; }
                else if (vakit == "?" && s >= 1 && s <= 6) s += 12; // "saat 3'te" gündüz sayılır
            }
            t = new TimeSpan(s, d, 0); return true;
        }

        static void SaatBul(Metin m, out TimeSpan? bas, out TimeSpan? son)
        {
            bas = son = null; TimeSpan t, t2;
            const string V = @"(?:(sabah|öğleden sonra|öğlen|akşam|gece)\s+)?(?:saat\s+)?";
            Match x = m.Bul(B + V + @"(\d{1,2})[:.](\d{2})\s*[-–]\s*(\d{1,2})[:.](\d{2})" + S);
            if (x.Success && SaatYap(int.Parse(x.Groups[2].Value), int.Parse(x.Groups[3].Value), x.Groups[1].Value, out t)
                && SaatYap(int.Parse(x.Groups[4].Value), int.Parse(x.Groups[5].Value), x.Groups[1].Value, out t2) && t2 > t)
            { bas = t; son = t2; m.Sil(x); return; }
            x = m.Bul(B + V + @"(\d{1,2})[:.](\d{2})" + Ek + S);
            if (x.Success && SaatYap(int.Parse(x.Groups[2].Value), int.Parse(x.Groups[3].Value), x.Groups[1].Value, out t)) { bas = t; m.Sil(x); return; }
            const string Bucuk = @"(?:\s+(buçuk)(?:ta)?|" + Ek + ")";
            x = m.Bul(B + @"(sabah|öğleden sonra|öğlen|akşam|gece)\s+(?:saat\s+)?(\d{1,2})" + Bucuk + S);
            if (!x.Success) x = m.Bul(B + @"()saat\s+(\d{1,2})" + Bucuk + S);
            if (!x.Success) x = m.Bul(B + @"()(\d{1,2})(?:\s+(buçukta)|['’](?:de|da|te|ta))" + S);
            if (x.Success && SaatYap(int.Parse(x.Groups[2].Value), x.Groups[3].Success ? 30 : 0, x.Groups[1].Value == "" ? "?" : x.Groups[1].Value, out t)) { bas = t; m.Sil(x); }
        }

        static string Temizle(string s, string yedek)
        {
            s = Regex.Replace(s, @"\s+", " ").Trim(' ', ',', '.', ';', ':', '-', '–');
            return Dil.Buyut(s.Length == 0 ? yedek.Trim() : s);
        }

        public static Is IsOku(string yazi, DateTime simdi)
        {
            var m = new Metin(yazi); var i = new Is(); DateTime bugun = simdi.Date;
            Match x = m.Bul(B + @"(?:her\s+hafta\s?içi|hafta\s?içi(?:\s+her\s+gün)?)" + S);
            if (x.Success) { i.tekrar = "1,2,3,4,5"; m.Sil(x); }
            else
            {
                x = m.Bul(B + @"her\s?gün" + S);
                if (x.Success) { i.tekrar = "1,2,3,4,5,6,7"; m.Sil(x); }
                else
                {
                    x = m.Bul(B + @"her\s+((?:" + Gunler + @")(?:(?:\s*,\s*|\s+ve\s+|\s+)(?:" + Gunler + @"))*)(?:\s+günü)?" + S);
                    if (x.Success)
                    {
                        i.tekrar = string.Join(",", Regex.Matches(x.Groups[1].Value, Gunler).Cast<Match>().Select(g => GunNo(g.Value)).Distinct().OrderBy(n => n).Select(n => n.ToString()).ToArray());
                        m.Sil(x);
                    }
                }
            }
            DateTime? gun = TarihBul(m, bugun);
            TimeSpan? bas, son; SaatBul(m, out bas, out son);
            if (bas.HasValue) i.saat = bugun.Add(bas.Value).ToString("HH:mm", CultureInfo.InvariantCulture);
            if (son.HasValue) i.bitis = bugun.Add(son.Value).ToString("HH:mm", CultureInfo.InvariantCulture);
            if (!gun.HasValue) gun = i.tekrar == "" && bas.HasValue && bugun.Add(bas.Value) < simdi ? bugun.AddDays(1) : bugun;
            i.tarih = Dil.Gun(gun.Value);
            i.baslik = Temizle(m.Asil, yazi);
            return i;
        }

        public static Hedef HedefOku(string yazi, DateTime simdi)
        {
            var m = new Metin(yazi); var h = new Hedef();
            DateTime? son = TarihBul(m, simdi.Date);
            if (son.HasValue) h.sonTarih = Dil.Gun(son.Value);
            foreach (Match x in Regex.Matches(m.Kucuk, @"(?<![\p{L}\d.,:])(\d{1,3}(?:\.\d{3})+|\d{1,9})(?![\p{L}\d'’.,:%])"))
            {
                int n; if (!int.TryParse(x.Groups[1].Value.Replace(".", ""), out n)) continue;
                if (n < 2 || (n >= 1900 && n <= 2100)) continue;
                h.hedef = n; m.Sil(x); break;
            }
            h.baslik = Temizle(m.Asil, yazi);
            return h;
        }

        public static string IsMetni(Is i, DateTime bugun)
        {
            var p = new List<string>();
            DateTime? d = Dil.GunOku(i.tarih);
            if (!string.IsNullOrEmpty(i.tekrar)) p.Add(Dil.TekrarAdi(i.tekrar).ToLower(Dil.Tr));
            else if (d.HasValue) p.Add(d.Value.Date == bugun.Date ? "bugün" : d.Value.ToString("d MMMM yyyy", Dil.Tr));
            if (!string.IsNullOrEmpty(i.saat)) p.Add(i.saat + (string.IsNullOrEmpty(i.bitis) ? "" : "-" + i.bitis));
            p.Add(i.baslik);
            return string.Join(" ", p.ToArray());
        }

        public static string HedefMetni(Hedef h)
        {
            DateTime? d = Dil.GunOku(h.sonTarih);
            return (h.hedef > 1 ? h.hedef + " " : "") + h.baslik + (d.HasValue ? " " + d.Value.ToString("d MMMM yyyy", Dil.Tr) : "");
        }
    }

    public static class Takvim
    {
        class Oz { public string Deger; public Dictionary<string, string> P = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); }
        class Kayit
        {
            public string Uid = "", Ad = ""; public DateTime Bas; public TimeSpan Sure; public bool TumGun; public TimeZoneInfo Tz;
            public Dictionary<string, string> Kural; public List<DateTime> Haric = new List<DateTime>(); public List<DateTime> Ekstra = new List<DateTime>(); public DateTime? Yerine;
        }

        static readonly Dictionary<string, string> Iana = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
            {"Europe/Istanbul","Turkey Standard Time"},{"Asia/Istanbul","Turkey Standard Time"},{"Turkey","Turkey Standard Time"},
            {"UTC","UTC"},{"Etc/UTC","UTC"},{"GMT","UTC"},{"Europe/London","GMT Standard Time"},{"Europe/Berlin","W. Europe Standard Time"},
            {"Europe/Vienna","W. Europe Standard Time"},{"Europe/Zurich","W. Europe Standard Time"},{"Europe/Amsterdam","W. Europe Standard Time"},{"Europe/Rome","W. Europe Standard Time"},
            {"Europe/Stockholm","W. Europe Standard Time"},{"Europe/Paris","Romance Standard Time"},{"Europe/Brussels","Romance Standard Time"},{"Europe/Madrid","Romance Standard Time"},
            {"Europe/Athens","GTB Standard Time"},{"Europe/Moscow","Russian Standard Time"},{"Asia/Baku","Azerbaijan Standard Time"},{"Asia/Dubai","Arabian Standard Time"},{"Asia/Riyadh","Arab Standard Time"},
            {"America/New_York","Eastern Standard Time"},{"America/Chicago","Central Standard Time"},{"America/Denver","Mountain Standard Time"},{"America/Los_Angeles","Pacific Standard Time"},
            {"Asia/Tokyo","Tokyo Standard Time"},{"Asia/Kolkata","India Standard Time"},{"Asia/Shanghai","China Standard Time"} };

        static TimeZoneInfo Dilim(string id, Dictionary<string, TimeSpan> tanimli)
        {
            if (string.IsNullOrEmpty(id)) return TimeZoneInfo.Local;
            string w; if (!Iana.TryGetValue(id, out w)) w = id;
            try { return TimeZoneInfo.FindSystemTimeZoneById(w); } catch (Exception) { }
            TimeSpan o; if (tanimli.TryGetValue(id, out o)) return TimeZoneInfo.CreateCustomTimeZone(id, o, id, id);
            return TimeZoneInfo.Local;
        }

        static string Coz(string s) { return Regex.Replace(s, @"\\([\\;,nN])", x => x.Groups[1].Value.ToLowerInvariant() == "n" ? " " : x.Groups[1].Value).Trim(); }

        static DateTime Zaman(string v, TimeZoneInfo tz)
        {
            v = v.Trim();
            if (v.Length == 8) return DateTime.ParseExact(v, "yyyyMMdd", CultureInfo.InvariantCulture);
            DateTime d = DateTime.ParseExact(v.TrimEnd('Z'), "yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture);
            if (v.EndsWith("Z")) d = DateTime.SpecifyKind(TimeZoneInfo.ConvertTime(d, TimeZoneInfo.Utc, tz), DateTimeKind.Unspecified);
            return d;
        }

        static DateTime Yerel(DateTime d, TimeZoneInfo tz)
        {
            if (tz.IsInvalidTime(d)) d = d.AddHours(1);
            return DateTime.SpecifyKind(TimeZoneInfo.ConvertTime(DateTime.SpecifyKind(d, DateTimeKind.Unspecified), tz, TimeZoneInfo.Local), DateTimeKind.Unspecified);
        }

        static TimeSpan Uzunluk(string v)
        {
            Match m = Regex.Match(v, @"^([+-]?)P(?:(\d+)W)?(?:(\d+)D)?(?:T(?:(\d+)H)?(?:(\d+)M)?(?:(\d+)S)?)?$");
            Func<int, int> n = i => m.Groups[i].Success ? int.Parse(m.Groups[i].Value) : 0;
            return new TimeSpan(n(2) * 7 + n(3), n(4), n(5), n(6));
        }

        public static string TakvimAdi(string ics)
        {
            Match m = Regex.Match(ics, @"^X-WR-CALNAME[^:\r\n]*:(.+?)\r?$", RegexOptions.Multiline);
            return m.Success ? Coz(m.Groups[1].Value) : "Takvim";
        }

        public static List<Etkinlik> Oku(string ics, DateTime bas, DateTime son)
        {
            if (ics.IndexOf("BEGIN:VCALENDAR", StringComparison.OrdinalIgnoreCase) < 0) throw new FormatException("Bu adres bir takvim dosyası vermiyor.");
            string[] satirlar = Regex.Replace(ics, @"\r?\n[ \t]", "").Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            var dilimler = new Dictionary<string, TimeSpan>(StringComparer.OrdinalIgnoreCase);
            var kayitlar = new List<Kayit>(); List<KeyValuePair<string, Oz>> e = null; string tzid = null; int ic = 0; bool standart = false;
            foreach (string s in satirlar)
            {
                string u = s.Trim().ToUpperInvariant();
                if (u == "BEGIN:VEVENT") { e = new List<KeyValuePair<string, Oz>>(); ic = 0; continue; }
                if (u == "END:VEVENT") { Kayit k = Cevir(e, dilimler); if (k != null) kayitlar.Add(k); e = null; continue; }
                if (e == null)
                {
                    if (u == "BEGIN:STANDARD") standart = true; else if (u == "END:STANDARD") standart = false;
                    else if (u.StartsWith("TZID:")) tzid = s.Substring(5).Trim();
                    else if (standart && tzid != null && u.StartsWith("TZOFFSETTO:"))
                    {
                        Match o = Regex.Match(u, @"([+-])(\d{2})(\d{2})");
                        if (o.Success) { var t = new TimeSpan(int.Parse(o.Groups[2].Value), int.Parse(o.Groups[3].Value), 0); dilimler[tzid] = o.Groups[1].Value == "-" ? t.Negate() : t; }
                    }
                    continue;
                }
                if (u.StartsWith("BEGIN:")) { ic++; continue; }  // alarm gibi iç bölümler
                if (u.StartsWith("END:")) { ic--; continue; }
                if (ic > 0) continue;
                Match m = Regex.Match(s, "^([A-Za-z0-9-]+)((?:;[^=:;]+=(?:\"[^\"]*\"|[^;:\"]*)(?:,\"[^\"]*\")*)*):(.*)$");
                if (!m.Success) continue;
                var oz = new Oz { Deger = m.Groups[3].Value };
                foreach (Match p in Regex.Matches(m.Groups[2].Value, ";([^=]+)=(\"[^\"]*\"|[^;]*)")) oz.P[p.Groups[1].Value] = p.Groups[2].Value.Trim('"');
                e.Add(new KeyValuePair<string, Oz>(m.Groups[1].Value.ToUpperInvariant(), oz));
            }
            var sonuc = new List<Etkinlik>();
            foreach (Kayit k in kayitlar)
            {
                var haric = new HashSet<DateTime>(k.Haric);
                if (!k.Yerine.HasValue) foreach (Kayit y in kayitlar) if (y.Yerine.HasValue && y.Uid == k.Uid) haric.Add(TimeZoneCevir(y.Yerine.Value, y.Tz, k.Tz, k.TumGun));
                IEnumerable<DateTime> baslar = k.Kural != null && !k.Yerine.HasValue ? Tekrarlar(k, son.AddDays(1)) : new[] { k.Bas };
                foreach (DateTime b in baslar.Concat(k.Ekstra).Distinct())
                {
                    if (haric.Contains(b)) continue;
                    DateTime yb = k.TumGun ? b : Yerel(b, k.Tz); DateTime ys = yb + k.Sure;
                    if (yb < son && (ys > bas || (k.Sure == TimeSpan.Zero && yb >= bas)))
                        sonuc.Add(new Etkinlik { Ad = k.Ad, Bas = yb, Son = ys, TumGun = k.TumGun });
                }
            }
            return sonuc.OrderBy(x => x.Bas).ToList();
        }

        static DateTime TimeZoneCevir(DateTime d, TimeZoneInfo a, TimeZoneInfo b, bool tumGun)
        {
            if (tumGun || a.Id == b.Id) return d;
            return DateTime.SpecifyKind(TimeZoneInfo.ConvertTime(DateTime.SpecifyKind(d, DateTimeKind.Unspecified), a, b), DateTimeKind.Unspecified);
        }

        static Kayit Cevir(List<KeyValuePair<string, Oz>> e, Dictionary<string, TimeSpan> dilimler)
        {
            try
            {
                Func<string, Oz> al = ad => e.Where(q => q.Key == ad).Select(q => q.Value).FirstOrDefault();
                Func<Oz, TimeZoneInfo> dilim = o =>
                {
                    if (o.Deger.EndsWith("Z")) return TimeZoneInfo.Utc;
                    string id; o.P.TryGetValue("TZID", out id); return Dilim(id, dilimler);
                };
                Oz b = al("DTSTART"); if (b == null) return null;
                Oz st = al("STATUS"); if (st != null && st.Deger.Trim().ToUpperInvariant() == "CANCELLED" && al("RECURRENCE-ID") == null) return null;
                var k = new Kayit { Tz = dilim(b), TumGun = b.Deger.Trim().Length == 8 };
                k.Bas = Zaman(b.Deger, k.Tz);
                Oz x = al("UID"); if (x != null) k.Uid = x.Deger;
                x = al("SUMMARY"); k.Ad = x == null || x.Deger.Trim() == "" ? "(Başlıksız)" : Coz(x.Deger);
                x = al("DTEND"); Oz su = al("DURATION");
                if (x != null) k.Sure = k.TumGun ? Zaman(x.Deger, k.Tz) - k.Bas : TimeZoneCevir(Zaman(x.Deger, dilim(x)), dilim(x), TimeZoneInfo.Utc, false) - TimeZoneCevir(k.Bas, k.Tz, TimeZoneInfo.Utc, false);
                else if (su != null) k.Sure = Uzunluk(su.Deger.Trim());
                else k.Sure = k.TumGun ? TimeSpan.FromDays(1) : TimeSpan.Zero;
                if (k.Sure < TimeSpan.Zero) k.Sure = TimeSpan.Zero;
                x = al("RRULE");
                if (x != null) k.Kural = x.Deger.Trim().Split(';').Select(p => p.Split('=')).Where(p => p.Length == 2).GroupBy(p => p[0].ToUpperInvariant()).ToDictionary(p => p.Key, p => p.First()[1].ToUpperInvariant());
                foreach (var o in e.Where(p => p.Key == "EXDATE" || p.Key == "RDATE"))
                    foreach (string v in o.Value.Deger.Split(','))
                    {
                        if (v.Contains("/")) continue;
                        TimeZoneInfo tz = v.EndsWith("Z") ? TimeZoneInfo.Utc : dilim(o.Value);
                        (o.Key == "EXDATE" ? k.Haric : k.Ekstra).Add(TimeZoneCevir(Zaman(v, tz), tz, k.Tz, k.TumGun));
                    }
                x = al("RECURRENCE-ID");
                if (x != null)
                {
                    k.Yerine = TimeZoneCevir(Zaman(x.Deger, dilim(x)), dilim(x), k.Tz, k.TumGun);
                    if (st != null && st.Deger.Trim().ToUpperInvariant() == "CANCELLED") { k.Bas = DateTime.MinValue.AddDays(2); k.Sure = TimeSpan.Zero; }
                }
                return k;
            }
            catch (FormatException) { return null; }
        }

        // Kuralı gün gün yürüyerek açar. Tekrar sayısı (COUNT) doğru çıksın diye ilk günden başlar.
        static IEnumerable<DateTime> Tekrarlar(Kayit k, DateTime son)
        {
            var r = k.Kural; string v;
            string sik = r.TryGetValue("FREQ", out v) ? v : "";
            int aralik = r.TryGetValue("INTERVAL", out v) ? Math.Max(1, int.Parse(v)) : 1;
            int sayi = r.TryGetValue("COUNT", out v) ? int.Parse(v) : int.MaxValue;
            DateTime bitis = DateTime.MaxValue;
            if (r.TryGetValue("UNTIL", out v)) { bitis = Zaman(v, k.Tz); if (v.Length == 8) bitis = bitis.AddDays(1).AddSeconds(-1); else if (k.TumGun) bitis = bitis.Date; }
            var gunler = new List<KeyValuePair<int, int>>(); // sıra, haftanın günü
            string[] kod = { "", "MO", "TU", "WE", "TH", "FR", "SA", "SU" };
            if (r.TryGetValue("BYDAY", out v)) foreach (Match m in Regex.Matches(v, @"([+-]?\d+)?(MO|TU|WE|TH|FR|SA|SU)"))
                gunler.Add(new KeyValuePair<int, int>(m.Groups[1].Success ? int.Parse(m.Groups[1].Value) : 0, Array.IndexOf(kod, m.Groups[2].Value)));
            Func<string, List<int>> liste = ad => r.TryGetValue(ad, out v) ? v.Split(',').Select(int.Parse).ToList() : null;
            List<int> ayGun = liste("BYMONTHDAY"), aylar = liste("BYMONTH"), sira = liste("BYSETPOS");
            int hb = r.TryGetValue("WKST", out v) ? Math.Max(1, Array.IndexOf(kod, v)) : 1;
            DateTime ilk = k.Bas.Date; Func<DateTime, DateTime> haftaBasi = d => d.AddDays(-((Dil.HaftaGunu(d) - hb + 7) % 7));

            Func<DateTime, bool> ayIci = d =>
            {
                int ag = DateTime.DaysInMonth(d.Year, d.Month);
                if (ayGun != null && !ayGun.Any(g => (g > 0 ? g : ag + 1 + g) == d.Day)) return false;
                if (gunler.Count > 0) return gunler.Any(g => g.Value == Dil.HaftaGunu(d) && (g.Key == 0 || g.Key == (d.Day - 1) / 7 + 1 || g.Key == -((ag - d.Day) / 7 + 1)));
                return ayGun != null || d.Day == ilk.Day;
            };
            Func<DateTime, bool> uyar = d =>
            {
                if (aylar != null && !aylar.Contains(d.Month)) return false;
                switch (sik)
                {
                    case "DAILY":
                        return (d - ilk).Days % aralik == 0 && (gunler.Count == 0 || gunler.Any(g => g.Value == Dil.HaftaGunu(d))) && (ayGun == null || ayIci(d));
                    case "WEEKLY":
                        return (haftaBasi(d) - haftaBasi(ilk)).Days / 7 % aralik == 0 && (gunler.Count == 0 ? d.DayOfWeek == ilk.DayOfWeek : gunler.Any(g => g.Value == Dil.HaftaGunu(d)));
                    case "MONTHLY":
                        if (((d.Year - ilk.Year) * 12 + d.Month - ilk.Month) % aralik != 0 || !ayIci(d)) return false;
                        if (sira == null) return true;
                        var hepsi = Enumerable.Range(1, DateTime.DaysInMonth(d.Year, d.Month)).Where(g => ayIci(new DateTime(d.Year, d.Month, g))).ToList();
                        int y = hepsi.IndexOf(d.Day); return sira.Any(q => q > 0 ? q - 1 == y : hepsi.Count + q == y);
                    case "YEARLY":
                        return (d.Year - ilk.Year) % aralik == 0 && (aylar != null || d.Month == ilk.Month) && ayIci(d);
                    default: return d == ilk;
                }
            };
            for (DateTime d = ilk; d < son && sayi > 0; d = d.AddDays(1))
            {
                DateTime t = d + k.Bas.TimeOfDay;
                if (t > bitis) yield break;
                if (d == ilk || uyar(d)) { sayi--; yield return t; }
            }
        }
    }

    public class Cumle { public string Ana = ""; public string Devam = ""; }

    public static class Plan
    {
        public static bool GundeVar(Is i, DateTime gun)
        {
            DateTime? t = Dil.GunOku(i.tarih); if (!t.HasValue) return false;
            if (string.IsNullOrEmpty(i.tekrar)) return t.Value == gun;
            return gun >= t.Value && i.tekrar.Split(',').Contains(Dil.HaftaGunu(gun).ToString());
        }

        static Satir Cevir(Is i, DateTime gun)
        {
            var s = new Satir { Anahtar = i.id + Dil.Gun(gun), Baslik = i.baslik, Is = i, Gun = gun };
            TimeSpan? b = Dil.SaatOku(i.saat), e = Dil.SaatOku(i.bitis);
            if (b.HasValue) s.Bas = gun + b.Value;
            if (b.HasValue && e.HasValue) s.Son = gun + e.Value;
            s.Yapildi = string.IsNullOrEmpty(i.tekrar) ? !string.IsNullOrEmpty(i.yapildi) : i.yapilanGunler != null && i.yapilanGunler.Contains(Dil.Gun(gun));
            return s;
        }

        public static List<Satir> Gun(Veri v, List<Etkinlik> et, DateTime gun, DateTime simdi)
        {
            var l = new List<Satir>(); bool bugun = gun == simdi.Date;
            foreach (Etkinlik e in et.Where(x => x.Bas < gun.AddDays(1) && (x.Son > gun || x.Bas >= gun)))
            {
                bool tum = e.TumGun || (e.Bas <= gun && e.Son >= gun.AddDays(1));
                var s = new Satir { Anahtar = "t" + e.Ad + e.Bas.Ticks, Baslik = e.Ad, Gun = gun, TumGun = tum };
                if (!tum) { s.Bas = e.Bas; if (e.Son > e.Bas) s.Son = e.Son; }
                l.Add(s);
            }
            foreach (Is i in v.isler)
            {
                if (GundeVar(i, gun))
                {
                    Satir s = Cevir(i, gun);
                    // Bitirilen iş, bitirildiği gün listede görünür.
                    if (bugun || !s.Yapildi) l.Add(s);
                }
                else if (bugun && string.IsNullOrEmpty(i.tekrar))
                {
                    DateTime? t = Dil.GunOku(i.tarih);
                    bool bitti = !string.IsNullOrEmpty(i.yapildi);
                    if (t.HasValue && t.Value < gun && (!bitti || i.yapildi == Dil.Gun(gun)))
                    { Satir s = Cevir(i, t.Value); s.Gecikme = (gun - t.Value).Days; s.Bas = s.Son = null; l.Add(s); }
                }
            }
            return l.OrderBy(s => s.Yapildi ? 1 : 0).ThenBy(s => s.TumGun ? 0 : s.Bas.HasValue ? 1 : 2)
                    .ThenBy(s => s.Bas ?? DateTime.MinValue).ThenByDescending(s => s.Gecikme).ToList();
        }

        static bool Acik(Satir s, DateTime simdi)
        {
            if (s.TumGun) return false;
            return s.Takvim ? (s.Son ?? s.Bas.Value) > simdi : !s.Yapildi;
        }

        static string Say(int randevu, int isSay)
        {
            var p = new List<string>();
            if (randevu > 0) p.Add(randevu + " randevun");
            if (isSay > 0) p.Add(isSay + " işin");
            return string.Join(" ve ", p.ToArray());
        }

        static string Kisa(string s) { return s.Length > 48 ? s.Substring(0, 46).TrimEnd() + "…" : s; }

        public static Cumle Konus(Veri v, List<Etkinlik> et, DateTime simdi)
        {
            var c = new Cumle(); int h = simdi.Hour;
            string selam = h >= 5 && h < 11 ? "Günaydın." : h >= 11 && h < 18 ? "İyi günler." : h >= 18 && h < 23 ? "İyi akşamlar." : "İyi geceler.";
            var bugun = Gun(v, et, simdi.Date, simdi); var acik = bugun.Where(s => Acik(s, simdi)).ToList();
            Satir simdiki = acik.FirstOrDefault(s => s.Bas.HasValue && s.Son.HasValue && s.Bas <= simdi && s.Son > simdi);
            Satir sonraki = acik.Where(s => s.Bas.HasValue && s.Bas > simdi).OrderBy(s => s.Bas).FirstOrDefault();
            int r = acik.Count(s => s.Takvim), n = acik.Count(s => !s.Takvim);

            if (sonraki != null && (sonraki.Bas.Value - simdi).TotalMinutes <= 60)
            {
                c.Ana = Kisa(sonraki.Baslik) + ", " + Dil.Sure(sonraki.Bas.Value - simdi) + " sonra.";
                c.Devam = acik.Count > 1 ? "Bugün " + Say(r, n) + " var." : "Bugün başka işin yok.";
            }
            else if (simdiki != null)
            {
                c.Ana = "Şu an: " + Kisa(simdiki.Baslik) + ".";
                c.Devam = Dil.SaatEkli(simdiki.Son.Value) + " bitiyor." + (sonraki != null ? " Sonra " + Dil.SaatEkli(sonraki.Bas.Value) + " " + Kisa(sonraki.Baslik) + "." : "");
            }
            else if (acik.Count > 0)
            {
                Satir geciken = acik.Where(s => s.Gecikme > 0).OrderByDescending(s => s.Gecikme).FirstOrDefault();
                c.Ana = h >= 20 || h < 5 ? "Bugünden " + (r + n) + " iş kaldı." : selam + " Bugün " + Say(r, n) + " var.";
                if (sonraki != null) c.Devam = "Sırada " + Dil.SaatEkli(sonraki.Bas.Value) + " " + Kisa(sonraki.Baslik) + ".";
                else if (geciken != null) c.Devam = "Önce " + (geciken.Gecikme == 1 ? "dünden" : geciken.Gecikme + " gün önceden") + " kalan: " + Kisa(geciken.Baslik) + ".";
                else c.Devam = "Şununla başla: " + Kisa(acik[0].Baslik) + ".";
            }
            else
            {
                bool bitti = bugun.Any(s => s.Yapildi);
                DateTime yg = simdi.Date.AddDays(1); var yarin = Gun(v, et, yg, simdi).Where(s => !s.TumGun).ToList();
                if (bitti) c.Ana = "Bugünün işleri bitti.";
                else c.Ana = selam + (bugun.Any(s => s.TumGun) ? " Bugün: " + Kisa(bugun.First(s => s.TumGun).Baslik) + "." : bugun.Count > 0 ? " Bugünkü randevuların bitti." : " Bugün planın yok.");
                if (yarin.Count > 0)
                {
                    Satir ilk = yarin.FirstOrDefault(s => s.Bas.HasValue);
                    c.Devam = "Yarın " + Say(yarin.Count(s => s.Takvim), yarin.Count(s => !s.Takvim)) + " var" + (ilk != null ? ", " + (yarin.Count > 1 ? "ilki " : "") + Dil.SaatEkli(ilk.Bas.Value) + "." : ".");
                }
                else c.Devam = bitti ? "Yarın için henüz planın yok." : "Aşağıya yaz, sırasını ben tutarım.";
            }
            return c;
        }

        public static string HedefDurumu(Hedef h, DateTime bugun)
        {
            if (h.simdi >= h.hedef) return "Tamamlandı";
            DateTime? s = Dil.GunOku(h.sonTarih); int kalan = h.hedef - h.simdi;
            string k = h.hedef > 1 ? kalan.ToString("N0", Dil.Tr) + " kaldı" : "";
            if (!s.HasValue) return k;
            int g = (s.Value - bugun.Date).Days;
            string z = g < 0 ? "süresi " + -g + " gün önce doldu" : g == 0 ? "bugün son gün" : g + " gün var";
            return Dil.Buyut(k == "" ? z : k + ", " + z);
        }
    }
}
