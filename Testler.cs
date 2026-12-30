using System; using System.Linq; using System.Collections.Generic; using Asistan;
static class T {
  static int hata, say;
  static void Esit(string ad, object b, object g) { say++; if (!Equals(b, g)) { hata++; Console.WriteLine("HATA " + ad + "\n  beklenen: " + b + "\n  gelen:    " + g); } }
  static readonly DateTime N = new DateTime(2026,12,30,13,20,0); // çarşamba
  static void I(string y, string b, string t, string s, string tk) { Is i = Okuyucu.IsOku(y, N); Esit(y, b+"|"+t+"|"+s+"|"+tk, i.baslik+"|"+i.tarih+"|"+i.saat+(i.bitis==""?"":"-"+i.bitis)+"|"+i.tekrar); }
  static void H(string y, string b, int n, string t) { Hedef h = Okuyucu.HedefOku(y, N); Esit(y, b+"|"+n+"|"+t, h.baslik+"|"+h.hedef+"|"+h.sonTarih); }
  static int Main() {
    Console.OutputEncoding = System.Text.Encoding.UTF8;
    I("yarın 15:00 diş hekimi","Diş hekimi","2026-12-31","15:00","");
    I("fatura öde","Fatura öde","2026-12-30","","");
    I("İstanbul'a bilet al cuma","İstanbul'a bilet al","2027-01-01","","");
    I("5 ocakta saat 3'te toplantı","Toplantı","2027-01-05","15:00","");
    I("akşam 8'de anneyi ara","Anneyi ara","2026-12-30","20:00","");
    I("akşam 8 buçukta maç","Maç","2026-12-30","20:30","");
    I("09:00 spor","Spor","2026-12-31","09:00","");
    I("14:00-15:30 ders çalış","Ders çalış","2026-12-30","14:00-15:30","");
    I("her gün 07:30 yürüyüş","Yürüyüş","2026-12-30","07:30","1,2,3,4,5,6,7");
    I("hafta içi 08:15 servise bin","Servise bin","2026-12-30","08:15","1,2,3,4,5");
    I("her salı ve perşembe 19:00 kurs","Kurs","2026-12-30","19:00","2,4");
    I("pazar alışverişi","Pazar alışverişi","2026-12-30","","");
    I("cuma namazı","Cuma namazı","2027-01-01","","");
    I("haftaya pazartesi rapor gönder","Rapor gönder","2027-01-04","","");
    I("3 gün sonra kargoyu al","Kargoyu al","2027-01-02","","");
    I("15.30 kahve","Kahve","2026-12-30","15:30","");
    I("12.01 vergi","Vergi","2027-01-12","","");
    I("2 ekmek al","2 ekmek al","2026-12-30","","");
    I("yarın","Yarın","2026-12-31","","");
    I("31.02 olmaz","31.02 olmaz","2026-12-30","","");
    I("saat 25:00 garip","Saat 25:00 garip","2026-12-30","","");
    H("20 video çek 31 ocak'a kadar","Video çek",20,"2027-01-31");
    H("500 kelime ezberle","Kelime ezberle",500,"");
    H("5.000 TL biriktir yıl sonuna kadar","TL biriktir",5000,"2026-12-31");
    H("YKS 2027'ye hazırlan","YKS 2027'ye hazırlan",1,"");
    H("portfolyo sitesini bitir","Portfolyo sitesini bitir",1,"");
    foreach (string y in new[]{"yarın 15:00 diş hekimi","her salı 19:00 kurs","14:00-15:30 ders çalış","haftaya cuma rapor","fatura öde"}) {
      Is a = Okuyucu.IsOku(y,N); Is b = Okuyucu.IsOku(Okuyucu.IsMetni(a,N),N); Esit("gidiş dönüş "+y, a.baslik+a.tarih+a.saat+a.bitis+a.tekrar, b.baslik+b.tarih+b.saat+b.bitis+b.tekrar); }
    Hedef ha = Okuyucu.HedefOku("20 video çek 31 ocak'a kadar",N), hb = Okuyucu.HedefOku(Okuyucu.HedefMetni(ha),N); Esit("hedef gidiş dönüş", ha.baslik+ha.hedef+ha.sonTarih, hb.baslik+hb.hedef+hb.sonTarih);
    foreach (var p in new Dictionary<string,string>{{"14:00","14:00'te"},{"09:30","09:30'da"},{"16:20","16:20'de"},{"20:00","20:00'de"},{"10:00","10:00'da"},{"13:40","13:40'ta"},{"18:45","18:45'te"},{"00:00","00:00'da"},{"19:00","19:00'da"}})
      Esit("ek "+p.Key, p.Value, Dil.SaatEkli(DateTime.Today + TimeSpan.Parse(p.Key)));

    string ics = string.Join("\r\n", new[]{ "BEGIN:VCALENDAR","X-WR-CALNAME:Ailem\\, ev",
      "BEGIN:VTIMEZONE","TZID:Ozel/Bolge","BEGIN:STANDARD","TZOFFSETTO:+0300","END:STANDARD","END:VTIMEZONE",
      "BEGIN:VEVENT","UID:1","DTSTART;TZID=Europe/Istanbul:20261230T160000","DTEND;TZID=Europe/Istanbul:20261230T170000","SUMMARY:Uzun başl"," ık\\, iki satır","BEGIN:VALARM","SUMMARY:alarm","END:VALARM","END:VEVENT",
      "BEGIN:VEVENT","UID:2","DTSTART:20261230T110000Z","DTEND:20261230T113000Z","SUMMARY:utc","END:VEVENT",
      "BEGIN:VEVENT","UID:3","DTSTART;VALUE=DATE:20261231","DTEND;VALUE=DATE:20270101","SUMMARY:tüm gün","END:VEVENT",
      "BEGIN:VEVENT","UID:4","DTSTART;TZID=Europe/Istanbul:20261201T090000","DTEND;TZID=Europe/Istanbul:20261201T093000","RRULE:FREQ=WEEKLY;BYDAY=TU,WE,TH","EXDATE;TZID=Europe/Istanbul:20261231T090000","SUMMARY:haftalık","END:VEVENT",
      "BEGIN:VEVENT","UID:4","RECURRENCE-ID;TZID=Europe/Istanbul:20261230T090000","DTSTART;TZID=Europe/Istanbul:20261230T103000","DTEND;TZID=Europe/Istanbul:20261230T110000","SUMMARY:haftalık kaydı","END:VEVENT",
      "BEGIN:VEVENT","UID:5","DTSTART;VALUE=DATE:20000102","RRULE:FREQ=YEARLY","SUMMARY:doğum günü","END:VEVENT",
      "BEGIN:VEVENT","UID:6","DTSTART;TZID=Europe/Istanbul:20261228T080000","DURATION:PT15M","RRULE:FREQ=DAILY;COUNT=3","SUMMARY:üç kez","END:VEVENT",
      "BEGIN:VEVENT","UID:7","DTSTART;TZID=Europe/Istanbul:20261001T120000","DURATION:PT1H","RRULE:FREQ=MONTHLY;BYDAY=MO,TU,WE,TH,FR;BYSETPOS=-1","SUMMARY:ay sonu","END:VEVENT",
      "BEGIN:VEVENT","UID:8","DTSTART;TZID=Ozel/Bolge:20261230T200000","DURATION:PT1H","SUMMARY:özel","END:VEVENT",
      "BEGIN:VEVENT","UID:9","STATUS:CANCELLED","DTSTART:20261230T200000Z","SUMMARY:iptal","END:VEVENT",
      "BEGIN:VEVENT","UID:10","DTSTART;TZID=Europe/Istanbul:20261209T210000","DURATION:PT1H","RRULE:FREQ=WEEKLY;INTERVAL=2;UNTIL=20261230T180000Z","SUMMARY:iki haftada bir","END:VEVENT",
      "END:VCALENDAR" });
    var l = Takvim.Oku(ics, N.Date, N.Date.AddDays(4));
    Func<DateTime,string> k = d => TimeZoneInfo.ConvertTime(DateTime.SpecifyKind(d,DateTimeKind.Unspecified), TimeZoneInfo.Local, TimeZoneInfo.FindSystemTimeZoneById("Turkey Standard Time")).ToString("dd HH:mm");
    string gelen = string.Join("\n", l.Select(e => (e.TumGun ? e.Bas.ToString("dd")+" tüm" : k(e.Bas)) + " " + e.Ad).OrderBy(x=>x,StringComparer.Ordinal).ToArray());
    Esit("takvim", string.Join("\n", new[]{"02 tüm doğum günü","30 08:00 üç kez","30 10:30 haftalık kaydı","30 14:00 utc","30 16:00 Uzun başlık, iki satır","30 20:00 özel","31 12:00 ay sonu","31 tüm tüm gün"}), gelen);
    Esit("takvim adı","Ailem, ev",Takvim.TakvimAdi(ics));

    var v = new Veri(); var bos = new List<Etkinlik>();
    Func<string> c = () => { var q = Plan.Konus(v,bos,N); return q.Ana+" "+q.Devam; };
    Esit("boş","İyi günler. Bugün planın yok. Aşağıya yaz, sırasını ben tutarım.",c());
    v.isler.Add(Okuyucu.IsOku("fatura öde",N)); Esit("tek","İyi günler. Bugün 1 işin var. Şununla başla: Fatura öde.",c());
    v.isler.Add(Okuyucu.IsOku("18:00 spor",N)); Esit("iki","İyi günler. Bugün 2 işin var. Sırada 18:00'de Spor.",c());
    v.isler.Add(Okuyucu.IsOku("13:45 ara",N)); Esit("yakın","Ara, 25 dakika sonra. Bugün 3 işin var.",c());
    foreach (Is i in v.isler) i.yapildi = "2026-12-30"; Esit("bitti","Bugünün işleri bitti. Yarın için henüz planın yok.",c());
    v.isler.Add(Okuyucu.IsOku("yarın 09:30 ders",N)); Esit("yarın","Bugünün işleri bitti. Yarın 1 işin var, 09:30'da.",c());
    var g = new Is{baslik="Eski",tarih="2026-12-28"}; v.isler.Add(g); Esit("geciken","İyi günler. Bugün 1 işin var. Önce 2 gün önceden kalan: Eski.",c());
    Esit("ertesi gün bitenler gizli", 2, Plan.Gun(v,bos,N.Date.AddDays(1),N.AddDays(1)).Count);
    Veri v2 = Json.Oku<Veri>(Json.Yaz(v)); Esit("json", Json.Yaz(v), Json.Yaz(v2));
    Esit("hedef durumu","13 kaldı, 32 gün var",Plan.HedefDurumu(new Hedef{hedef=20,simdi=7,sonTarih="2027-01-31"},N));
    Console.WriteLine(say+" kontrol, "+hata+" hata"); return hata;
  }
}
