# Günce

Windows masaüstünde duran günlük planlama widget'ı. "yarın 15:00 diş hekimi" gibi düz Türkçe bir cümleyi tarihe, saate ve işe çevirir.

<img src="ekran/widget.png" alt="Widget: günün işleri, zaman şeridi ve hedefler" width="420">

## Özellikler

- **Türkçe cümle okuma:** "akşam 8 buçukta maç", "her salı ve perşembe 19:00 kurs", "haftaya pazartesi rapor gönder"
- **Tekrar eden işler ve sayılı hedefler:** "20 video çek 31 ocak'a kadar"
- **Takvim bağlantısı:** Google Takvim'in iCal adresiyle randevuları gösterir. Adres bilgisayarda şifreli saklanır.
- **Hatırlatma:** Saati yaklaşan iş için bildirim
- **Güvenli kayıt:** Dosya yarım yazılmaz, her zaman bir yedek tutulur

## Kullanılanlar

C#, WPF, .NET Framework 4. Ek paket gerekmez, Windows'un kendi derleyicisi yeterlidir.

## Derleme ve kurulum

Git Bash'te derle:

```bash
bash derle.sh
```

PowerShell'de kur. Program `Asistan` adıyla Belgeler\Asistan klasörüne kopyalanır ve açılışta başlar:

```powershell
.\kur.ps1
```

## Testler

```bash
MSYS2_ARG_CONV_EXCL='*' /c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe /nologo /codepage:65001 /out:testler.exe /r:System.Web.Extensions.dll /r:System.Security.dll Cekirdek.cs Testler.cs
./testler.exe
```
