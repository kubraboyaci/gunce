// Masaüstünde duran pencere.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using WF = System.Windows.Forms;

[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]
[assembly: AssemblyTitle("Asistan")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace Asistan
{
    // Günün şeridi: geçen saatler dolar, randevular ve saatli işler üstünde durur.
    class Serit : FrameworkElement
    {
        public DateTime Simdi; public List<Satir> Satirlar = new List<Satir>();
        static Brush F(string s) { var b = (Brush)new BrushConverter().ConvertFromString(s); b.Freeze(); return b; }
        static readonly Brush Yol = F("#2C1F4C"), Gecen = F("#4A3A78"), Mango = F("#FFC145"), Pembe = F("#FF6B94"), Beyaz = F("#FFFFFF"), Soluk = F("#B9ACD6"), Zemin = F("#1A1230");
        protected override Size MeasureOverride(Size s) { return new Size(double.IsInfinity(s.Width) ? 360 : s.Width, 44); }
        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth; var saatli = Satirlar.Where(x => x.Bas.HasValue).ToList(); DateTime g = Simdi.Date;
            double a = 7; if (Simdi.Hour < 7 || saatli.Any(x => (x.Bas.Value - g).TotalHours < 7)) a = 0;
            Func<double, double> X = h => Math.Max(0, Math.Min(w, (h - a) / (24 - a) * w));
            const double y = 6, k = 12; double s = (Simdi - g).TotalHours;
            var yol = new RectangleGeometry(new Rect(0, y, w, k), 6, 6);
            dc.DrawGeometry(Yol, null, yol);
            dc.PushClip(yol); dc.DrawRectangle(Gecen, null, new Rect(0, y, X(s), k)); dc.Pop();
            foreach (Satir r in saatli)
            {
                double x0 = X((r.Bas.Value - g).TotalHours), x1 = r.Son.HasValue ? X((r.Son.Value - g).TotalHours) : x0;
                x0 = Math.Min(x0, w - k); x1 = Math.Max(x1, x0 + k);
                bool gecti = r.Yapildi || (r.Takvim && (r.Son ?? r.Bas.Value) <= Simdi);
                dc.PushOpacity(gecti ? 0.4 : 1);
                dc.DrawRoundedRectangle(r.Takvim ? Pembe : Mango, new Pen(Zemin, 1.5), new Rect(x0, y, x1 - x0, k), 6, 6); dc.Pop();
            }
            double n = Math.Max(3, Math.Min(w - 3, X(s)));
            dc.DrawRoundedRectangle(Beyaz, new Pen(Zemin, 2), new Rect(n - 3, 0, 6, k + 12), 3, 3);
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            foreach (int h in a == 0 ? new[] { 0, 6, 12, 18, 24 } : new[] { 7, 12, 18, 24 })
            {
                var t = new FormattedText(h == 24 ? "24" : h.ToString(), Dil.Tr, FlowDirection.LeftToRight, new Typeface("Segoe UI Variable Small, Segoe UI"), 12, Soluk, dpi);
                dc.DrawText(t, new Point(Math.Max(0, Math.Min(w - t.Width, X(h) - t.Width / 2)), 27));
            }
        }
    }

    class Uygulama
    {
        static readonly DateTime Basla = DateTime.Now;
        DateTime? sabitSaat; string klasor; string resim; string denemeTakvim; bool acikAyar;
        DateTime Simdi { get { return sabitSaat.HasValue ? sabitSaat.Value : DateTime.Now; } }
        string VeriYolu { get { return System.IO.Path.Combine(klasor, "veriler.json"); } }
        string AyarYolu { get { return System.IO.Path.Combine(klasor, "ayarlar.json"); } }

        Window p; Veri veri; Ayar ayar; string sonIcerik = "";
        List<Etkinlik> etkinlikler = new List<Etkinlik>(); string takvimHata = ""; bool cekiyor;
        Serit serit = new Serit(); WF.NotifyIcon tepsi; FileSystemWatcher izci;
        readonly HashSet<string> bildirilen = new HashSet<string>();
        bool hedefModu; Is duzIs; Hedef duzHedef; DateTime sonGun; bool gorunurlukKapali;

        T B<T>(string ad) where T : class { return p.FindName(ad) as T; }
        Brush R(string ad) { return (Brush)p.Resources[ad]; }

        [STAThread]
        static int Main(string[] a)
        {
            var u = new Uygulama { klasor = AppDomain.CurrentDomain.BaseDirectory };
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] == "--veri") u.klasor = a[++i];
                else if (a[i] == "--resim") u.resim = a[++i];
                else if (a[i] == "--simdi") u.sabitSaat = DateTime.Parse(a[++i], System.Globalization.CultureInfo.InvariantCulture);
                else if (a[i] == "--takvim") u.denemeTakvim = a[++i];
                else if (a[i] == "--ayar") u.acikAyar = true;
            }
            bool ilk;
            using (new Mutex(true, "AsistanWidget" + (u.resim == null ? "" : Guid.NewGuid().ToString()), out ilk))
            {
                if (!ilk) return 0;
                Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = Dil.Tr;
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                app.DispatcherUnhandledException += (s, e) =>
                {
                    try { File.AppendAllText(System.IO.Path.Combine(u.klasor, "hata.txt"), DateTime.Now + "\r\n" + e.Exception + "\r\n\r\n"); } catch (Exception) { }
                    e.Handled = u.p != null && u.p.IsLoaded;
                    if (!e.Handled) app.Shutdown(1);
                };
                app.Startup += (s, e) => u.Kur();
                return app.Run();
            }
        }

        void Kur()
        {
            using (var r = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("Pencere.xaml"), Encoding.UTF8))
                p = (Window)XamlReader.Parse(r.ReadToEnd());
            p.Language = XmlLanguage.GetLanguage("tr-TR");
            Directory.CreateDirectory(klasor);
            VeriOku(); ayar = Dosya.Oku<Ayar>(AyarYolu);
            B<ContentControl>("SeritYeri").Content = serit;
            Baglantilar(); TurGoster(); Tazele();
            if (acikAyar) AyarAc(true);
            if (denemeTakvim != null) { etkinlikler = Takvim.Oku(File.ReadAllText(denemeTakvim, Encoding.UTF8), Simdi.Date, Simdi.Date.AddDays(8)); Tazele(); }
            if (resim != null) { ResimYaz(); return; }

            p.SourceInitialized += (s, e) => MasaustuneTuttur();
            Yerlestir(); p.Show(); Yerlestir();
            p.SizeChanged += (s, e) => SigdirYukseklik();
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += (s, e) => p.Dispatcher.BeginInvoke(new Action(Yerlestir));
            Microsoft.Win32.SystemEvents.PowerModeChanged += (s, e) => { if (e.Mode == Microsoft.Win32.PowerModes.Resume) p.Dispatcher.BeginInvoke(new Action(() => { Tazele(); TakvimCek(); })); };
            Tepsi(); Izle();
            var saat = new DispatcherTimer { Interval = TimeSpan.FromSeconds(20) }; saat.Tick += (s, e) => { Tazele(); Hatirlat(); }; saat.Start();
            var cek = new DispatcherTimer { Interval = TimeSpan.FromMinutes(10) }; cek.Tick += (s, e) => TakvimCek(); cek.Start();
            TakvimCek();
        }

        // ---------- veri ----------
        void VeriOku()
        {
            veri = Dosya.Oku<Veri>(VeriYolu);
            if (veri.isler == null) veri.isler = new List<Is>(); if (veri.hedefler == null) veri.hedefler = new List<Hedef>();
            sonIcerik = File.Exists(VeriYolu) ? File.ReadAllText(VeriYolu, Encoding.UTF8) : "";
        }
        void Kaydet() { sonIcerik = Json.Yaz(veri); Dosya.Yaz(VeriYolu, sonIcerik); Tazele(true); }
        void AyarKaydet() { Dosya.Yaz(AyarYolu, Json.Yaz(ayar)); }

        // Dosya dışarıdan değişirse (örneğin başka bir program iş eklerse) ekranı yeniler.
        void Izle()
        {
            izci = new FileSystemWatcher(klasor, "veriler.json");
            var bekle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            bekle.Tick += (s, e) =>
            {
                bekle.Stop();
                try { if (File.Exists(VeriYolu) && File.ReadAllText(VeriYolu, Encoding.UTF8) != sonIcerik) { VeriOku(); Vazgec(); Tazele(true); } }
                catch (IOException) { bekle.Start(); }
            };
            FileSystemEventHandler h = (s, e) => p.Dispatcher.BeginInvoke(new Action(() => { bekle.Stop(); bekle.Start(); }));
            izci.Changed += h; izci.Created += h; izci.Renamed += (s, e) => h(s, e); izci.EnableRaisingEvents = true;
        }

        // ---------- takvim ----------
        static string Sifrele(string s) { return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(s), null, DataProtectionScope.CurrentUser)); }
        static string Ac(string s) { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(s), null, DataProtectionScope.CurrentUser)); }

        static string Indir(string adres)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | (SecurityProtocolType)12288;
            var i = (HttpWebRequest)WebRequest.Create(adres);
            i.Timeout = i.ReadWriteTimeout = 20000; i.UserAgent = "Mozilla/5.0 (calendar reader)"; i.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            i.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
            using (var c = i.GetResponse()) using (var r = new StreamReader(c.GetResponseStream(), Encoding.UTF8)) return r.ReadToEnd();
        }

        static string HataMetni(Exception x)
        {
            var w = x as WebException; var c = w == null ? null : w.Response as HttpWebResponse;
            if (c != null && ((int)c.StatusCode == 404 || (int)c.StatusCode == 403 || (int)c.StatusCode == 401)) return "adres geçersiz ya da takvim herkese kapalı. Gizli adresi yeniden kopyala";
            if (w != null) return "internete ya da takvim sunucusuna ulaşılamadı";
            if (x is CryptographicException) return "kayıtlı adres açılamadı. Takvimi kaldırıp yeniden bağla";
            return "bu adres bir takvim vermiyor. “iCal biçiminde gizli adres”i kopyaladığından emin ol";
        }

        void TakvimCek()
        {
            if (cekiyor) return;
            var k = ayar.takvimler.ToList(); if (k.Count == 0) { etkinlikler.Clear(); takvimHata = ""; Tazele(); return; }
            cekiyor = true; DateTime b = Simdi.Date;
            Task.Factory.StartNew(() =>
            {
                var l = new List<Etkinlik>(); string h = "";
                foreach (TakvimKaydi t in k)
                    try { l.AddRange(Takvim.Oku(Indir(Ac(t.gizliAdres)), b, b.AddDays(8))); }
                    catch (Exception x) { h = t.ad + " okunamadı: " + HataMetni(x) + "."; }
                p.Dispatcher.BeginInvoke(new Action(() =>
                {
                    cekiyor = false;
                    // Bağlantı koptuysa son bilinen randevular ekranda kalır.
                    if (h == "" || l.Count > 0 || etkinlikler.Count == 0) etkinlikler = l;
                    takvimHata = h; Tazele();
                }));
            });
        }

        void TakvimBagla()
        {
            var kutu = B<TextBox>("TakvimAdres"); string s = kutu.Text.Trim();
            if (s.StartsWith("webcal://", StringComparison.OrdinalIgnoreCase)) s = "https://" + s.Substring(9);
            Uri u; if (!Uri.TryCreate(s, UriKind.Absolute, out u) || u.Scheme != "https") { Mesaj("Adres https:// ile başlamalı."); return; }
            var d = B<Button>("TakvimEkle"); d.IsEnabled = false; Mesaj("Takvim okunuyor…");
            Task.Factory.StartNew(() =>
            {
                string ad = null, h = null;
                try { string ics = Indir(s); Takvim.Oku(ics, DateTime.Today, DateTime.Today.AddDays(8)); ad = Takvim.TakvimAdi(ics); } catch (Exception x) { h = HataMetni(x); }
                p.Dispatcher.BeginInvoke(new Action(() =>
                {
                    d.IsEnabled = true;
                    if (h != null) { Mesaj(Dil.Buyut(h) + "."); return; }
                    ayar.takvimler.Add(new TakvimKaydi { ad = ad, gizliAdres = Sifrele(s) }); AyarKaydet(); kutu.Clear();
                    Mesaj(ad + " bağlandı."); AyarListesi(); TakvimCek();
                }));
            });
        }
        void Mesaj(string s) { var t = B<TextBlock>("TakvimMesaj"); t.Text = s; t.Visibility = Visibility.Visible; }

        // ---------- ekran ----------
        void Tazele(bool zorla = false)
        {
            DateTime n = Simdi;
            if (n.Date != sonGun && sonGun != default(DateTime) && resim == null) { sonGun = n.Date; TakvimCek(); }
            sonGun = n.Date;
            Cumle c = Plan.Konus(veri, etkinlikler, n); List<Satir> bugun = Plan.Gun(veri, etkinlikler, n.Date, n);
            B<TextBlock>("TarihYazi").Text = Dil.Buyut(n.ToString("d MMMM dddd", Dil.Tr));
            B<TextBlock>("AnaCumle").Text = c.Ana; B<TextBlock>("DevamCumle").Text = c.Devam;
            serit.Simdi = n; serit.Satirlar = bugun; serit.InvalidateVisual();
            AutomationProperties.SetName(serit, "Günün şeridi, saat " + Dil.Saat(n));
            var uy = B<TextBlock>("Uyari"); uy.Text = takvimHata; uy.Visibility = takvimHata == "" ? Visibility.Collapsed : Visibility.Visible;

            var l = B<StackPanel>("Liste");
            // Listede bir şeyle uğraşılıyorsa saat ilerledi diye elinden alma.
            if (!zorla && l.Children.Count > 0 && (l.IsKeyboardFocusWithin || l.IsMouseOver)) return;
            l.Children.Clear();
            if (bugun.Count > 0) { Bolum(l, "Bugün"); foreach (Satir s in bugun) l.Children.Add(SatirYap(s, n)); }
            var ileri = new List<Satir>();
            for (int g = 1; g <= 7; g++)
                foreach (Satir s in Plan.Gun(veri, etkinlikler, n.Date.AddDays(g), n))
                    if (s.Is == null || string.IsNullOrEmpty(s.Is.tekrar) || (g == 1 && !Plan.GundeVar(s.Is, n.Date))) ileri.Add(s);
            var uzak = veri.isler.Where(i => string.IsNullOrEmpty(i.tekrar) && string.IsNullOrEmpty(i.yapildi) && Dil.GunOku(i.tarih) > n.Date.AddDays(7))
                .OrderBy(i => i.tarih).ThenBy(i => i.saat).Select(i => new Satir { Is = i, Baslik = i.baslik, Gun = Dil.GunOku(i.tarih).Value, Bas = Dil.SaatOku(i.saat).HasValue ? Dil.GunOku(i.tarih) + Dil.SaatOku(i.saat) : null });
            ileri.AddRange(uzak);
            if (ileri.Count > 0)
            {
                Bolum(l, "Sonraki günler"); DateTime son = DateTime.MinValue;
                foreach (Satir s in ileri.Take(6)) { l.Children.Add(IleriSatir(s, n, s.Gun != son)); son = s.Gun; }
                if (ileri.Count > 6) l.Children.Add(new TextBlock { Text = (ileri.Count - 6) + " plan daha var", FontSize = 13, Foreground = R("Soluk"), Margin = new Thickness(96, 4, 0, 0) });
            }
            if (veri.hedefler.Count > 0) { Bolum(l, "Hedefler"); foreach (Hedef h in veri.hedefler.OrderBy(h => h.simdi >= h.hedef ? 1 : 0).ThenBy(h => string.IsNullOrEmpty(h.sonTarih) ? "9999" : h.sonTarih)) l.Children.Add(HedefYap(h, n)); }
            if (l.Children.Count == 0)
            {
                Bolum(l, "Böyle yazabilirsin");
                l.Children.Add(Ornek("yarın 15:00 diş hekimi", false)); l.Children.Add(Ornek("her gün 21:00 kitap oku", false)); l.Children.Add(Ornek("20 kitap oku 30 Haziran'a kadar", true));
            }
        }

        UIElement Ornek(string s, bool hedef)
        {
            var b = new Button { Content = (hedef ? "Hedef: " : "İş: ") + s, HorizontalContentAlignment = HorizontalAlignment.Left, Foreground = R("Soluk"), Margin = new Thickness(-10, 2, 0, 0) };
            b.Click += (o, e) => { hedefModu = hedef; TurGoster(); var g = B<TextBox>("Giris"); g.Text = s; g.CaretIndex = s.Length; g.Focus(); };
            return b;
        }

        void Bolum(StackPanel l, string s)
        {
            l.Children.Add(new TextBlock { Text = s, FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = R("Yazi"), Margin = new Thickness(0, l.Children.Count == 0 ? 6 : 20, 0, 4) });
        }

        Button Simge(string glif, string ad, Action a)
        {
            var b = new Button { Style = (Style)p.Resources["Simge"], Content = glif, ToolTip = ad };
            AutomationProperties.SetName(b, ad); b.Click += (s, e) => a(); return b;
        }

        // Düzenle ve sil düğmeleri yalnızca üstüne gelince ya da klavyeyle ulaşınca görünür.
        void Gizli(FrameworkElement satir, UIElement dugmeler)
        {
            dugmeler.Opacity = 0;
            MouseEventHandler g = (s, e) => dugmeler.Opacity = satir.IsMouseOver || satir.IsKeyboardFocusWithin ? 1 : 0;
            satir.MouseEnter += g; satir.MouseLeave += g; satir.IsKeyboardFocusWithinChanged += (s, e) => dugmeler.Opacity = satir.IsMouseOver || satir.IsKeyboardFocusWithin ? 1 : 0;
        }

        Grid Satirlik(params GridLength[] w)
        {
            var g = new Grid { Background = Brushes.Transparent, MinHeight = 36 };
            foreach (GridLength x in w) g.ColumnDefinitions.Add(new ColumnDefinition { Width = x });
            return g;
        }
        static void Koy(Grid g, UIElement e, int s) { Grid.SetColumn(e, s); g.Children.Add(e); }

        UIElement SatirYap(Satir s, DateTime n)
        {
            var g = Satirlik(new GridLength(34), new GridLength(1, GridUnitType.Star), GridLength.Auto, GridLength.Auto);
            bool gecti = s.Yapildi || (s.Takvim && !s.TumGun && (s.Son ?? s.Bas.Value) <= n);
            var ad = new TextBlock { Text = s.Baslik, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Foreground = R(gecti ? "Soluk" : "Yazi"), Margin = new Thickness(0, 6, 8, 6) };
            if (s.Yapildi) ad.TextDecorations = TextDecorations.Strikethrough;
            Koy(g, ad, 1);
            if (s.Takvim)
                Koy(g, new Rectangle { Width = 5, Height = 20, RadiusX = 2.5, RadiusY = 2.5, Fill = R("Pembe"), Opacity = gecti ? 0.4 : 1, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(8, 0, 0, 0), ToolTip = "Takvimden" }, 0);
            else Koy(g, Kutu(s, ad, n), 0);
            string sag = s.TumGun ? "tüm gün" : s.Gecikme == 1 ? "dünden kaldı" : s.Gecikme > 1 ? s.Gecikme + " gün gecikti" : s.Bas.HasValue ? Dil.Saat(s.Bas.Value) + (s.Son.HasValue ? "–" + Dil.Saat(s.Son.Value) : "") : "";
            bool kacti = !s.Takvim && !s.Yapildi && s.Bas.HasValue && (s.Son ?? s.Bas.Value) < n;
            Koy(g, new TextBlock { Text = sag, FontSize = 13.5, VerticalAlignment = VerticalAlignment.Center, Foreground = R(!s.Yapildi && (s.Gecikme > 0 || kacti) ? "Mango" : "Soluk") }, 2);
            if (s.Is != null) Araclar(g, 3, () => Duzenle(s.Is), () => { veri.isler.Remove(s.Is); Kaydet(); }, s.Baslik);
            return g;
        }

        void Araclar(Grid g, int sutun, Action duzenle, Action sil, string ad)
        {
            // Yer kaplamasın diye sağ kenarın üstüne biner.
            var a = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            a.Children.Add(Simge("\uE70F", "Düzenle: " + ad, duzenle)); a.Children.Add(Simge("\uE74D", "Sil: " + ad, sil));
            var z = new Border { Background = new SolidColorBrush(Color.FromRgb(0x1A, 0x12, 0x30)), Child = a, HorizontalAlignment = HorizontalAlignment.Right, Padding = new Thickness(8, 0, 0, 0) };
            Grid.SetColumnSpan(z, sutun + 1); Koy(g, z, 0); Grid.SetColumnSpan(z, sutun + 1); Gizli(g, z);
        }

        Button Kutu(Satir s, TextBlock ad, DateTime n)
        {
            var daire = new Border { Width = 20, Height = 20, CornerRadius = new CornerRadius(7), BorderThickness = new Thickness(2), BorderBrush = R("Mango"), Background = s.Yapildi ? R("Mango") : Brushes.Transparent, Opacity = s.Yapildi ? 0.6 : 1 };
            var tik = new TextBlock { Text = "\uE73E", FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 12, Foreground = R("Murekkep"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, RenderTransformOrigin = new Point(.5, .5), Visibility = s.Yapildi ? Visibility.Visible : Visibility.Hidden };
            daire.Child = tik;
            var b = new Button { Content = daire, Padding = new Thickness(0), Width = 30, Height = 30, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(-5, 0, 0, 0) };
            AutomationProperties.SetName(b, (s.Yapildi ? "Geri al: " : "Bitir: ") + s.Baslik);
            b.Click += (o, e) =>
            {
                string gun = Dil.Gun(s.Gun), bugun = Dil.Gun(n.Date); bool bitir = !s.Yapildi;
                Action yaz = () =>
                {
                    if (string.IsNullOrEmpty(s.Is.tekrar)) s.Is.yapildi = bitir ? bugun : "";
                    else { if (s.Is.yapilanGunler == null) s.Is.yapilanGunler = new List<string>(); s.Is.yapilanGunler.Remove(gun); if (bitir) s.Is.yapilanGunler.Add(gun); }
                    Kaydet();
                };
                if (!bitir || !SystemParameters.ClientAreaAnimation) { yaz(); return; }
                b.IsHitTestVisible = false; daire.Background = R("Mango"); tik.Visibility = Visibility.Visible; ad.TextDecorations = TextDecorations.Strikethrough;
                var o2 = new ScaleTransform(0.4, 0.4); tik.RenderTransform = o2;
                var an = new DoubleAnimation(1, TimeSpan.FromMilliseconds(180)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
                o2.BeginAnimation(ScaleTransform.ScaleXProperty, an); o2.BeginAnimation(ScaleTransform.ScaleYProperty, an);
                var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(420) }; t.Tick += (q, w) => { t.Stop(); yaz(); }; t.Start();
            };
            return b;
        }

        UIElement IleriSatir(Satir s, DateTime n, bool gunYaz)
        {
            var g = Satirlik(new GridLength(96), new GridLength(1, GridUnitType.Star), GridLength.Auto, GridLength.Auto); g.MinHeight = 30;
            if (gunYaz) Koy(g, new TextBlock { Text = Dil.GunAdi(s.Gun, n), Foreground = R("Soluk"), VerticalAlignment = VerticalAlignment.Center }, 0);
            Koy(g, new TextBlock { Text = s.Baslik, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = s.Baslik, Foreground = R("Yazi"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) }, 1);
            Koy(g, new TextBlock { Text = s.TumGun ? "tüm gün" : s.Bas.HasValue ? Dil.Saat(s.Bas.Value) : "", FontSize = 13.5, Foreground = R("Soluk"), VerticalAlignment = VerticalAlignment.Center }, 2);
            if (s.Is != null) Araclar(g, 3, () => Duzenle(s.Is), () => { veri.isler.Remove(s.Is); Kaydet(); }, s.Baslik);
            return g;
        }

        UIElement HedefYap(Hedef h, DateTime n)
        {
            var k = new StackPanel { Background = Brushes.Transparent, Margin = new Thickness(0, 2, 0, 10) }; bool tamam = h.simdi >= h.hedef;
            var g = Satirlik(new GridLength(1, GridUnitType.Star), GridLength.Auto, GridLength.Auto);
            Koy(g, new TextBlock { Text = h.baslik, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Foreground = R(tamam ? "Soluk" : "Yazi"), Margin = new Thickness(0, 4, 8, 4) }, 0);
            var sag = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            if (h.hedef > 1)
            {
                var kutu = new TextBox { Text = h.simdi.ToString(), Background = R("Kabarik"), Padding = new Thickness(4, 0, 4, 0), MinWidth = 34, Height = 28, HorizontalContentAlignment = HorizontalAlignment.Center, ToolTip = "Sayıyı buradan da yazabilirsin" };
                AutomationProperties.SetName(kutu, h.baslik + ", şu anki sayı");
                Action yaz = () => { int v; if (int.TryParse(kutu.Text.Trim().Replace(".", ""), out v) && v >= 0) { if (v != h.simdi) { h.simdi = v; Kaydet(); } } else kutu.Text = h.simdi.ToString(); };
                kutu.LostKeyboardFocus += (s, e) => yaz(); kutu.KeyDown += (s, e) => { if (e.Key == Key.Enter) { yaz(); e.Handled = true; } };
                kutu.GotKeyboardFocus += (s, e) => kutu.SelectAll();
                sag.Children.Add(Simge("\uE738", "Bir azalt: " + h.baslik, () => { if (h.simdi > 0) { h.simdi--; Kaydet(); } }));
                sag.Children.Add(kutu);
                sag.Children.Add(new TextBlock { Text = " / " + h.hedef.ToString("N0", Dil.Tr), Foreground = R("Soluk"), VerticalAlignment = VerticalAlignment.Center });
                sag.Children.Add(Simge("\uE710", "Bir artır: " + h.baslik, () => { h.simdi++; Kaydet(); }));
            }
            else
            {
                var b = new Button { Content = tamam ? "Geri al" : "Tamamla", Background = R("Kabarik"), FontSize = 13.5, Padding = new Thickness(12, 5, 12, 5) };
                AutomationProperties.SetName(b, b.Content + ": " + h.baslik); b.Click += (s, e) => { h.simdi = tamam ? 0 : 1; Kaydet(); }; sag.Children.Add(b);
            }
            Koy(g, sag, 1); k.Children.Add(g);
            string d = Plan.HedefDurumu(h, n);
            var a = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            a.Children.Add(Simge("\uE70F", "Düzenle: " + h.baslik, () => Duzenle(h))); a.Children.Add(Simge("\uE74D", "Sil: " + h.baslik, () => { veri.hedefler.Remove(h); Kaydet(); }));
            Gizli(k, a);
            if (d == "") { sag.Children.Insert(0, a); return k; }
            if (h.hedef > 1)
            {
                double o = Math.Min(1, (double)h.simdi / h.hedef); var c = new Grid { Height = 6, Margin = new Thickness(0, 4, 0, 0) };
                c.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(o, GridUnitType.Star) }); c.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - o, GridUnitType.Star) });
                var y = new Border { Background = R("Kabarik"), CornerRadius = new CornerRadius(3) }; Grid.SetColumnSpan(y, 2); c.Children.Add(y);
                if (o > 0) c.Children.Add(new Border { Background = R("Mango"), CornerRadius = new CornerRadius(3), MinWidth = 6, HorizontalAlignment = HorizontalAlignment.Stretch });
                k.Children.Add(c);
            }
            var alt = new Grid { Height = 30 };
            alt.Children.Add(new TextBlock { Text = d, FontSize = 13, Foreground = R("Soluk"), VerticalAlignment = VerticalAlignment.Center });
            alt.Children.Add(a); k.Children.Add(alt);
            return k;
        }

        // ---------- ekleme ve düzenleme ----------
        void TurGoster()
        {
            foreach (bool h in new[] { false, true })
            {
                var t = B<Button>(h ? "HedefDugme" : "IsDugme"); bool secili = h == hedefModu;
                t.Background = secili ? R("Ustunde") : Brushes.Transparent; t.Foreground = R(secili ? "Yazi" : "Soluk");
                AutomationProperties.SetName(t, (h ? "Hedef ekle" : "İş ekle") + (secili ? ", seçili" : ""));
            }
            B<TextBlock>("Ipucu").Text = hedefModu ? "20 video çek 31 ocak" : "yarın 15:00 diş hekimi"; Onizle();
        }
        void Onizle()
        {
            var g = B<TextBox>("Giris"); var o = B<TextBlock>("Onizleme"); string s = g.Text.Trim();
            B<TextBlock>("Ipucu").Visibility = g.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            bool duz = duzIs != null || duzHedef != null; B<Button>("EkleDugme").Content = duz ? "Kaydet" : "Ekle";
            if (s.Length == 0) { o.Visibility = duz ? Visibility.Visible : Visibility.Collapsed; o.Text = "Vazgeçmek için Esc"; return; }
            DateTime n = Simdi; string m;
            if (hedefModu)
            {
                Hedef h = Okuyucu.HedefOku(s, n); DateTime? d = Dil.GunOku(h.sonTarih);
                m = h.baslik + (h.hedef > 1 ? ", hedef " + h.hedef.ToString("N0", Dil.Tr) : "") + (d.HasValue ? ", son gün " + d.Value.ToString("d MMMM", Dil.Tr) : "");
            }
            else
            {
                Is i = Okuyucu.IsOku(s, n);
                m = (i.tekrar != "" ? Dil.TekrarAdi(i.tekrar) : Dil.GunAdi(Dil.GunOku(i.tarih).Value, n)) + (i.saat != "" ? " " + i.saat + (i.bitis != "" ? "–" + i.bitis : "") : "") + ": " + i.baslik;
            }
            o.Text = m; o.Visibility = Visibility.Visible;
        }
        void Duzenle(object o)
        {
            duzIs = o as Is; duzHedef = o as Hedef; hedefModu = duzHedef != null; TurGoster();
            var g = B<TextBox>("Giris"); g.Text = duzIs != null ? Okuyucu.IsMetni(duzIs, Simdi.Date) : Okuyucu.HedefMetni(duzHedef);
            g.Focus(); g.SelectAll();
        }
        void Vazgec() { duzIs = null; duzHedef = null; B<TextBox>("Giris").Clear(); Onizle(); }
        void Ekle()
        {
            string s = B<TextBox>("Giris").Text.Trim(); if (s.Length == 0) { B<TextBox>("Giris").Focus(); return; }
            if (hedefModu)
            {
                Hedef h = Okuyucu.HedefOku(s, Simdi);
                if (duzHedef != null) { duzHedef.baslik = h.baslik; duzHedef.hedef = h.hedef; duzHedef.sonTarih = h.sonTarih; }
                else { veri.hedefler.Add(h); if (duzIs != null) veri.isler.Remove(duzIs); }
            }
            else
            {
                Is i = Okuyucu.IsOku(s, Simdi);
                if (duzIs != null) { duzIs.baslik = i.baslik; duzIs.tarih = i.tarih; duzIs.saat = i.saat; duzIs.bitis = i.bitis; duzIs.tekrar = i.tekrar; }
                else { veri.isler.Add(i); if (duzHedef != null) veri.hedefler.Remove(duzHedef); }
            }
            Vazgec(); Kaydet();
        }

        // ---------- ayarlar ----------
        void AyarAc(bool ac)
        {
            B<StackPanel>("AyarPanel").Visibility = ac ? Visibility.Visible : Visibility.Collapsed; B<DockPanel>("AnaPanel").Visibility = ac ? Visibility.Collapsed : Visibility.Visible;
            B<TextBlock>("TakvimMesaj").Visibility = Visibility.Collapsed; if (ac) AyarListesi(); else Tazele(true);
        }
        void AyarListesi()
        {
            var l = B<StackPanel>("TakvimListe"); l.Children.Clear();
            foreach (TakvimKaydi t in ayar.takvimler.ToList())
            {
                TakvimKaydi k = t; var d = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
                var b = new Button { Content = "Kaldır", Foreground = R("Soluk") }; AutomationProperties.SetName(b, "Kaldır: " + k.ad);
                b.Click += (s, e) => { ayar.takvimler.Remove(k); AyarKaydet(); AyarListesi(); etkinlikler.Clear(); TakvimCek(); };
                DockPanel.SetDock(b, Dock.Right); d.Children.Add(b);
                d.Children.Add(new TextBlock { Text = k.ad, Foreground = R("Yazi"), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }); l.Children.Add(d);
            }
            B<Button>("HatirlatDugme").Content = ayar.hatirlatmaDakika == 0 ? "Kapalı" : ayar.hatirlatmaDakika + " dakika önce";
            B<Button>("AcilisDugme").Content = File.Exists(Kisayol) ? "Açık" : "Kapalı";
        }
        static string Kisayol { get { return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Asistan.lnk"); } }
        void AcilisDegistir()
        {
            if (File.Exists(Kisayol)) File.Delete(Kisayol);
            else
            {
                string exe = Assembly.GetExecutingAssembly().Location; dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                dynamic k = sh.CreateShortcut(Kisayol); k.TargetPath = exe; k.WorkingDirectory = System.IO.Path.GetDirectoryName(exe); k.Save();
            }
            AyarListesi();
        }

        void Baglantilar()
        {
            var g = B<TextBox>("Giris"); AutomationProperties.SetName(g, "Yeni iş ya da hedef");
            g.TextChanged += (s, e) => Onizle();
            g.KeyDown += (s, e) => { if (e.Key == Key.Enter) { Ekle(); e.Handled = true; } else if (e.Key == Key.Escape) { Vazgec(); e.Handled = true; } };
            B<Button>("EkleDugme").Click += (s, e) => { Ekle(); g.Focus(); };
            B<Button>("IsDugme").Click += (s, e) => { hedefModu = false; TurGoster(); g.Focus(); };
            B<Button>("HedefDugme").Click += (s, e) => { hedefModu = true; TurGoster(); g.Focus(); };
            B<Button>("AyarDugme").Click += (s, e) => AyarAc(B<StackPanel>("AyarPanel").Visibility != Visibility.Visible);
            B<Button>("AyarKapat").Click += (s, e) => AyarAc(false);
            B<Button>("TakvimEkle").Click += (s, e) => TakvimBagla();
            B<TextBox>("TakvimAdres").KeyDown += (s, e) => { if (e.Key == Key.Enter) TakvimBagla(); };
            B<Button>("HatirlatDugme").Click += (s, e) => { int[] d = { 0, 5, 10, 15, 30, 60 }; ayar.hatirlatmaDakika = d[(Array.IndexOf(d, ayar.hatirlatmaDakika) + 1) % d.Length]; AyarKaydet(); AyarListesi(); };
            B<Button>("AcilisDugme").Click += (s, e) => AcilisDegistir();
            B<Button>("Cikis").Click += (s, e) => Kapat();
            B<Grid>("Baslik").MouseLeftButtonDown += (s, e) =>
            {
                double x = p.Left, y = p.Top; p.DragMove();
                if (x != p.Left || y != p.Top) { ayar.sol = p.Left; ayar.ust = p.Top; ayar.konumVar = true; AyarKaydet(); SigdirYukseklik(); }
            };
        }

        void Kapat() { if (tepsi != null) { tepsi.Visible = false; tepsi.Dispose(); } Application.Current.Shutdown(); }

        // ---------- masaüstü ----------
        void Yerlestir()
        {
            Rect a = SystemParameters.WorkArea; double sol = a.Right - p.Width - 28, ust = a.Top + 28;
            if (ayar.konumVar)
            {
                // Kayıtlı yer artık hiçbir ekranda değilse (ekran çıkarıldıysa) sağ üste dön.
                double gx = SystemParameters.VirtualScreenLeft, gy = SystemParameters.VirtualScreenTop;
                if (ayar.sol > gx - p.Width + 80 && ayar.sol < gx + SystemParameters.VirtualScreenWidth - 80 && ayar.ust >= gy - 10 && ayar.ust < gy + SystemParameters.VirtualScreenHeight - 80) { sol = ayar.sol; ust = ayar.ust; }
            }
            p.Left = sol; p.Top = ust; SigdirYukseklik();
        }
        void SigdirYukseklik()
        {
            var h = new WindowInteropHelper(p).Handle; double alt = SystemParameters.WorkArea.Bottom;
            if (h != IntPtr.Zero) { var e = WF.Screen.FromHandle(h); double o = VisualTreeHelper.GetDpi(p).DpiScaleY; alt = p.Top + (e.WorkingArea.Bottom / o - p.Top); }
            double m = Math.Max(420, alt - p.Top - 28); if (Math.Abs(p.MaxHeight - m) > 1) p.MaxHeight = m;
        }

        [StructLayout(LayoutKind.Sequential)] struct KONUM { public IntPtr h, sonra; public int x, y, w, b; public uint f; }
        [DllImport("user32.dll")] static extern IntPtr FindWindow(string c, string w);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")] static extern IntPtr SetWindowLongPtr(IntPtr h, int i, IntPtr v);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")] static extern IntPtr GetWindowLongPtr(IntPtr h, int i);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr s, int x, int y, int w, int b, uint f);

        void MasaustuneTuttur()
        {
            IntPtr h = new WindowInteropHelper(p).Handle;
            SetWindowLongPtr(h, -20, (IntPtr)(GetWindowLongPtr(h, -20).ToInt64() | 0x80));      // Alt+Tab'da görünmez
            IntPtr m = FindWindow("Progman", null); if (m != IntPtr.Zero) SetWindowLongPtr(h, -8, m); // "Masaüstünü göster" ile kaybolmaz
            HwndSource.FromHwnd(h).AddHook((IntPtr w, int msg, IntPtr wp, IntPtr lp, ref bool el) =>
            {
                if (msg == 0x46) { var k = (KONUM)Marshal.PtrToStructure(lp, typeof(KONUM)); if ((k.f & 4) == 0) { k.sonra = (IntPtr)1; Marshal.StructureToPtr(k, lp, false); } } // hep pencerelerin altında
                return IntPtr.Zero;
            });
            SetWindowPos(h, (IntPtr)1, 0, 0, 0, 0, 0x13);
        }

        void Tepsi()
        {
            using (var b = new System.Drawing.Bitmap(32, 32))
            {
                using (var g = System.Drawing.Graphics.FromImage(b))
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.FillEllipse(new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(255, 193, 69)), 1, 1, 30, 30);
                    g.DrawLines(new System.Drawing.Pen(System.Drawing.Color.FromArgb(26, 18, 48), 4) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round, LineJoin = System.Drawing.Drawing2D.LineJoin.Round }, new[] { new System.Drawing.Point(10, 17), new System.Drawing.Point(14, 21), new System.Drawing.Point(22, 12) });
                }
                tepsi = new WF.NotifyIcon { Icon = System.Drawing.Icon.FromHandle(b.GetHicon()), Text = "Asistan", Visible = true };
            }
            var m = new WF.ContextMenuStrip(); var gizle = m.Items.Add("Widget'ı gizle");
            Action cevir = () => { gorunurlukKapali = !gorunurlukKapali; if (gorunurlukKapali) p.Hide(); else p.Show(); gizle.Text = gorunurlukKapali ? "Widget'ı göster" : "Widget'ı gizle"; };
            gizle.Click += (s, e) => cevir(); m.Items.Add("Ayarlar").Click += (s, e) => { if (gorunurlukKapali) cevir(); AyarAc(true); };
            m.Items.Add("Kapat").Click += (s, e) => Kapat(); tepsi.ContextMenuStrip = m;
        }

        void Hatirlat()
        {
            if (ayar.hatirlatmaDakika == 0 || tepsi == null) return; DateTime n = Simdi;
            foreach (Satir s in Plan.Gun(veri, etkinlikler, n.Date, n).Where(x => x.Bas.HasValue && !x.Yapildi))
            {
                TimeSpan k = s.Bas.Value - n;
                if (k <= TimeSpan.Zero || k.TotalMinutes > ayar.hatirlatmaDakika || !bildirilen.Add(s.Anahtar + s.Bas.Value.Ticks)) continue;
                tepsi.ShowBalloonTip(10000, s.Baslik, Dil.Sure(k) + " sonra, saat " + Dil.SaatEkli(s.Bas.Value) + ".", WF.ToolTipIcon.None);
            }
        }

        // Yalnızca denemede: pencereyi duvar kâğıdı rengi üstünde resme çevirir.
        void ResimYaz()
        {
            p.WindowStartupLocation = WindowStartupLocation.Manual; p.Left = -9000; p.Top = 0; p.MaxHeight = 1300; p.Show();
            p.Dispatcher.BeginInvoke(new Action(() =>
            {
                double o = 1.5; var g = new DrawingVisual();
                using (var dc = g.RenderOpen()) { dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(10, 8, 20)), null, new Rect(0, 0, p.ActualWidth + 40, p.ActualHeight + 40)); dc.DrawRectangle(new VisualBrush((Visual)p.Content), null, new Rect(20, 20, p.ActualWidth, p.ActualHeight)); }
                var b = new RenderTargetBitmap((int)((p.ActualWidth + 40) * o), (int)((p.ActualHeight + 40) * o), 96 * o, 96 * o, PixelFormats.Pbgra32); b.Render(g);
                var k = new PngBitmapEncoder(); k.Frames.Add(BitmapFrame.Create(b)); using (var f = File.Create(resim)) k.Save(f);
                Application.Current.Shutdown();
            }), DispatcherPriority.ApplicationIdle);
        }
    }
}
