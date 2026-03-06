using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace KayzonKutuphane
{
    public enum MeslekTuru 
    { 
        Muhendis, 
        Doktor,
        Memur,
        Asker,
        Diger,
        Belirsiz
    }

    public class Kullanici
    {
        public string? Ad { get; set; }
        public string? Soyad { get; set; }
        public MeslekTuru Meslegi { get; set; }
        public List<string> OkunanGecmisi { get; set; } = new List<string>();
    }

    public class Yorum
    {
        public string? KullanıcıAd { get; set; }
        public string? Icerik { get; set; }
        public DateTime Tarih { get; set; }
        public override string ToString() => $"{KullanıcıAd} ({Tarih.ToShortDateString()}): {Icerik}";
    }

    public abstract class Kaynak
    {
        public string? Ad { get; set; }
        public string? Yazar { get; set; }
        public string? Kategori { get; set; }
        public string? ISBN { get; set; }
        public int Populerlik { get; set; }
        public double AlinanSure { get; set; }
        public List<Yorum> Yorumlar { get; set; } = new List<Yorum>();

        public abstract double TeslimSuresi();
        public abstract double CezaHesapla();

        public virtual void OzetGoster()
        {
            string etiket = Populerlik > 8000 ? " [*** POPÜLER ***]" : "";
            Console.WriteLine($"[{GetType().Name.ToUpper()}] {Ad} - {Yazar} ({Kategori}) | ISBN: {ISBN}{etiket}");
        }

        public void YorumEkle(string ad, string mesaj)
        {
            Yorumlar.Add(new Yorum { KullanıcıAd = ad, Icerik = mesaj, Tarih = DateTime.Now });
            Console.WriteLine(">> BAŞARILI: Yorum sisteme kaydedildi.");
        }

        public void YorumlariListele()
        {
            if (Yorumlar.Count > 0)
            {
                Console.WriteLine("   --- YAPILAN YORUMLAR ---");
                foreach (var y in Yorumlar) Console.WriteLine("   -> " + y.ToString());
            }
            else Console.WriteLine("   -> Henüz yorum yapılmamış.");
        }
    }

    public class Kitap : Kaynak 
    {
        public override double TeslimSuresi()=> 20;
        public override double CezaHesapla() => AlinanSure > 20 ? (AlinanSure - 20) * 5.0 : 0; 
    }
    public class Dergi : Kaynak 
    {
        public override double TeslimSuresi() => 7;
        public override double CezaHesapla() => AlinanSure > 7 ? (AlinanSure - 7) * 2.0 : 0;
    }
    public class Tez : Kaynak 
    {
        public override double TeslimSuresi() => 30;
        public override double CezaHesapla() => AlinanSure > 30 ? (AlinanSure - 30) * 10.0 : 0; 
    }
    public class Rapor : Kaynak 
    {
        public override double TeslimSuresi() => 3;
        public override double CezaHesapla() => AlinanSure > 3 ? (AlinanSure - 3) * 15.0 : 0; 
    }
    public class Sozluk : Kaynak 
    {
        public override double TeslimSuresi() => 14;
        public override double CezaHesapla() => AlinanSure > 14 ? (AlinanSure - 14) * 3.0 : 0;
    }
    public class Patent : Kaynak 
    {
        public override double TeslimSuresi() => 1;
        public override double CezaHesapla() => AlinanSure > 1 ? (AlinanSure - 1) * 50.0 : 0;
    }

    public abstract class YorumHandler
    {
        protected YorumHandler? _next;
        public void SetNext(YorumHandler next)
        {
            _next = next;
        }
        public abstract void Handle(Kullanici k, Kaynak kitap, string yorumMetni);
    }

    public class GecmisKontrolHandler : YorumHandler
    {
        public override void Handle(Kullanici k, Kaynak kitap, string yorumMetni)
        {
            if (!k.OkunanGecmisi.Contains(kitap.ISBN!))
            {
                Console.WriteLine($"!!! HATA: Sayın {k.Ad}, bu kitabı ödünç almadığınız için yorum yapamazsınız.");
                return;
            }
            if (_next != null) _next.Handle(k, kitap, yorumMetni);
        }
    }

    public class YorumEklemeHandler : YorumHandler
    {
        public override void Handle(Kullanici k, Kaynak kitap, string yorumMetni)
        {
            kitap.YorumEkle(k.Ad!, yorumMetni);
            KutuphaneYonetimi.Instance.IslemKaydet($"YORUM: {k.Ad} -> {kitap.Ad}");
        }
    }

    public abstract class KayitHandler 
    {
        protected KayitHandler? _next;
        public void SetNext(KayitHandler h) 
        {  
            _next = h; 
        }
        public abstract bool Dogrula(Kullanici k); 
    }

    public class BosAlanHandler : KayitHandler
    {
        public override bool Dogrula(Kullanici k)
        {
            if (string.IsNullOrWhiteSpace(k.Ad)) { Console.WriteLine("!!! HATA: İsim boş olamaz."); return false; }
            return _next == null ? true : _next.Dogrula(k);
        }
    }

    public class MeslekHandler : KayitHandler
    {
        public override bool Dogrula(Kullanici k)
        {
            if (k.Meslegi == MeslekTuru.Belirsiz) 
            {
                Console.WriteLine("!!! HATA: Meslek seçiniz.");
                return false; 
            }
            return _next == null ? true : _next.Dogrula(k);
        }
    }

    public class KutuphaneYonetimi
    {
        private static KutuphaneYonetimi? _instance;
        public List<Kullanici> Kullanicilar { get; set; } = new List<Kullanici>();
        public List<Kaynak> Arsiv { get; set; } = new List<Kaynak>();

        private KayitHandler? _kayitZinciri;
        private YorumHandler? _yorumZinciri;

        public static KutuphaneYonetimi Instance
        {
            get { if (_instance == null) _instance = new KutuphaneYonetimi(); return _instance; }
        }

        private KutuphaneYonetimi()
        {
            VerileriYukle();
            ZincirleriKur();
        }
        private void ZincirleriKur()
        {
            var k1 = new BosAlanHandler();
            var k2 = new MeslekHandler();
            k1.SetNext(k2);
            _kayitZinciri = k1;

            var y1 = new GecmisKontrolHandler();
            var y2 = new YorumEklemeHandler();
            y1.SetNext(y2);
            _yorumZinciri = y1;
        }

        public bool UyeEkle(Kullanici k)
        {
            if (_kayitZinciri!.Dogrula(k))
            {
                Kullanicilar.Add(k);
                IslemKaydet($"YENİ ÜYE: {k.Ad} ({k.Meslegi})");
                return true;
            }
            return false;
        }

        public void YorumYapZinciri(Kullanici k, string isbn, string metin)
        {
            var kitap = this[isbn];
            if (kitap == null) { Console.WriteLine("Kitap bulunamadı."); return; }
            _yorumZinciri!.Handle(k, kitap, metin);
        }

        public Kaynak this[string isbnKod]
        {
            get { return Arsiv.FirstOrDefault(k => k.ISBN == isbnKod)!; }
        }

        public void IslemKaydet(string mesaj)
        {
            string yol = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "Kutuphane_Islemleri.txt");
            try { using (StreamWriter sw = new StreamWriter(yol, true)) { sw.WriteLine($"[{DateTime.Now}] {mesaj}"); } } catch { }
        }

        public void OneriYap(Kullanici k)
        {
            Console.WriteLine($"\n--- {k.Ad} İçin Öneriler ---");
            List<string> ilgiAlanlari = new List<string>();
            switch (k.Meslegi)
            {
                case MeslekTuru.Muhendis: ilgiAlanlari.AddRange(new[] { "Yazılım", "Bilim", "Elektirik", "Teknoloji" }); break;
                case MeslekTuru.Doktor: ilgiAlanlari.AddRange(new[] { "Sağlık", "Bilim", "Doğa" }); break;
                case MeslekTuru.Memur: ilgiAlanlari.AddRange(new[] { "Eğitim", "Tarih", "Ekonomi", "Türkçe" }); break;
                case MeslekTuru.Asker: ilgiAlanlari.AddRange(new[] { "Tarih", "Siber" }); break;
                default: ilgiAlanlari.AddRange(new[] { "Roman", "Klasik", "Mizah", "Yabancı Dil" }); break;
            }
            var oneriler = Arsiv.Where(x => ilgiAlanlari.Contains(x.Kategori!)).Where(x => !k.OkunanGecmisi.Contains(x.ISBN!))
                .OrderByDescending(x => x.Populerlik).Take(10).ToList();

            if (oneriler.Count == 0) Console.WriteLine("Öneri bulunamadı.");
            else foreach (var item in oneriler) item.OzetGoster();
        }

        public void MasaustuneListeyiKaydet()
        {
            string yol = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "KutuphaneListesi.txt");
            try
            {
                using (StreamWriter sw = new StreamWriter(yol))
                {
                    sw.WriteLine($"LİSTE - {DateTime.Now}");
                    foreach (var k in Arsiv) sw.WriteLine($"[{k.GetType().Name}] {k.Ad} - {k.ISBN}");
                }
                Console.WriteLine($"Liste kaydedildi: {yol}");
            }
            catch { }
        }

        private void VerileriYukle()
        {
            Arsiv.Add(new Kitap { Ad = "Suç ve Ceza", Yazar = "Dostoyevski", Kategori = "Klasik", Populerlik = 6500, ISBN = "165-01-01" });
            Arsiv.Add(new Kitap { Ad = "Sefiller", Yazar = "Victor Hugo", Kategori = "Klasik", Populerlik = 3060, ISBN = "130-01-02" });
            Arsiv.Add(new Kitap { Ad = "Nutuk", Yazar = "M.K. Atatürk", Kategori = "Tarih", Populerlik = 9800, ISBN = "198-02-03" });
            Arsiv.Add(new Kitap { Ad = "Simyacı", Yazar = "Paulo Coelho", Kategori = "Roman", Populerlik = 8500, ISBN = "185-03-04" });
            Arsiv.Add(new Kitap { Ad = "1984", Yazar = "George Orwell", Kategori = "Bilim", Populerlik = 11000, ISBN = "111-04-05" });

            Arsiv.Add(new Dergi { Ad = "Bilim ve Teknik", Yazar = "Tübitak", Kategori = "Bilim", Populerlik = 2254, ISBN = "222-04-06" });
            Arsiv.Add(new Dergi { Ad = "National Geographic", Yazar = "NG Society", Kategori = "Doğa", Populerlik = 3498, ISBN = "234-05-07" });
            Arsiv.Add(new Dergi { Ad = "Atlas Tarih", Yazar = "Turkuvaz", Kategori = "Tarih", Populerlik = 35, ISBN = "235-02-08" });
            Arsiv.Add(new Dergi { Ad = "Popular Science", Yazar = "Bonnier", Kategori = "Bilim", Populerlik = 4440, ISBN = "244-04-09" });
            Arsiv.Add(new Dergi { Ad = "Uykusuz", Yazar = "Mizah Ekibi", Kategori = "Mizah", Populerlik = 6957, ISBN = "269-06-10" });

            Arsiv.Add(new Tez { Ad = "Yapay Zeka Mimarisi", Yazar = "Arda Y.", Kategori = "Yazılım", Populerlik = 6530, ISBN = "365-07-11" });
            Arsiv.Add(new Tez { Ad = "Nesnelerin İnterneti", Yazar = "Ayşe K.", Kategori = "Elektirik", Populerlik = 8000, ISBN = "380-08-12" });
            Arsiv.Add(new Tez { Ad = "Veri Madenciliği", Yazar = "Mehmet T.", Kategori = "Yazılım", Populerlik = 8750, ISBN = "387-07-13" });
            Arsiv.Add(new Tez { Ad = "Siber Güvenlik", Yazar = "Canan B.", Kategori = "Siber", Populerlik = 10000, ISBN = "310-09-14" });
            Arsiv.Add(new Tez { Ad = "Bulut Bilişim", Yazar = "Oğuz A.", Kategori = "Yazılım", Populerlik = 9500, ISBN = "395-07-15" });

            Arsiv.Add(new Rapor { Ad = "2024 Yılı Faaliyet Raporu", Yazar = "Yönetim", Kategori = "Doğa", Populerlik = 191, ISBN = "419-05-16" });
            Arsiv.Add(new Rapor { Ad = "İklim Değişikliği Raporu", Yazar = "BM", Kategori = "Doğa", Populerlik = 158, ISBN = "415-05-17" });
            Arsiv.Add(new Rapor { Ad = "Ekonomik Kalkınma", Yazar = "DPT", Kategori = "Ekonomi", Populerlik = 147, ISBN = "414-10-18" });
            Arsiv.Add(new Rapor { Ad = "Eğitim İstatistikleri", Yazar = "MEB", Kategori = "Eğitim", Populerlik = 107, ISBN = "410-11-19" });
            Arsiv.Add(new Rapor { Ad = "Sağlık Araştırması", Yazar = "WHO", Kategori = "Sağlık", Populerlik = 70, ISBN = "470-12-20" });

            Arsiv.Add(new Sozluk { Ad = "TDK Türkçe Sözlük", Yazar = "TDK Komisyon", Kategori = "Türkçe", Populerlik = 67, ISBN = "567-13-21" });
            Arsiv.Add(new Sozluk { Ad = "Redhouse İng-Tr", Yazar = "Redhouse", Kategori = "Yabancı Dil", Populerlik = 83, ISBN = "583-14-22" });
            Arsiv.Add(new Sozluk { Ad = "Osmanlıca Lügat", Yazar = "Şemseddin Sami", Kategori = "Tarih", Populerlik = 99, ISBN = "599-02-23" });
            Arsiv.Add(new Sozluk { Ad = "Bilişim Terimleri", Yazar = "TBD", Kategori = "Yazılım", Populerlik = 160, ISBN = "516-07-24" });
            Arsiv.Add(new Sozluk { Ad = "Oxford Dictionary", Yazar = "Oxford Press", Kategori = "Yabancı Dil", Populerlik = 33, ISBN = "533-14-25" });

            Arsiv.Add(new Patent { Ad = "Elektrikli Motor", Yazar = "Nikola Tesla", Kategori = "Elektirik", Populerlik = 15, ISBN = "615-08-26" });
            Arsiv.Add(new Patent { Ad = "Telefon", Yazar = "G. Bell", Kategori = "Siber", Populerlik = 10, ISBN = "610-09-27" });
            Arsiv.Add(new Patent { Ad = "Ampul", Yazar = "Edison", Kategori = "Tarih", Populerlik = 19, ISBN = "619-02-28" });
            Arsiv.Add(new Patent { Ad = "Radyo", Yazar = "Marconi", Kategori = "Siber", Populerlik = 27, ISBN = "627-09-29" });
            Arsiv.Add(new Patent { Ad = "Transistör", Yazar = "Bardeen", Kategori = "Elektirik", Populerlik = 42, ISBN = "642-08-30" });
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            KutuphaneYonetimi yonetim = KutuphaneYonetimi.Instance;

            while (true)
            {
                Console.WriteLine("\n=== KAYZON KÜTÜPHANE SİSTEMİ ===");
                Console.WriteLine("1. Arşivi Listele");
                Console.WriteLine("2. Üye Ol (Zincir Kontrolü)");
                Console.WriteLine("3. Ödünç Al / İade Et");
                Console.WriteLine("4. Öneri Sistemi");
                Console.WriteLine("5. Listeyi Kaydet");
                Console.WriteLine("6. Kaynak Bul ve Yorum Oku");
                Console.WriteLine("7. Yorum Yap (Zincir: Alındı mı Kontrolü)");
                Console.WriteLine("0. Çıkış");
                Console.Write("Seçim: ");
                string? secim = Console.ReadLine();

                switch (secim)
                {
                    case "1":
                        foreach (var k in yonetim.Arsiv) k.OzetGoster();
                        Console.WriteLine($"\nToplam {yonetim.Arsiv.Count} kaynak mevcut.");
                        break;

                    case "2":
                        Kullanici yeni = new Kullanici();
                        Console.Write("Adınız: "); yeni.Ad = Console.ReadLine()!;
                        Console.WriteLine("Meslek (0:Müh, 1:Dr, 2:Memur, 3:Asker, 4:Diğer): ");
                        yeni.Meslegi = MeslekTuru.Belirsiz;
                        if (int.TryParse(Console.ReadLine(), out int m) && m >= 0 && m <= 4) yeni.Meslegi = (MeslekTuru)m;

                        if (yonetim.UyeEkle(yeni)) Console.WriteLine("Üye kaydı başarıyla tamamlandı.");
                        else Console.WriteLine("Kayıt başarısız oldu.");
                        break;

                    case "3":
                        Console.Write("Kitap ISBN girin: ");
                        string? isbn = Console.ReadLine();
                        var kaynak = yonetim[isbn!];
                        if (kaynak != null)
                        {
                            Console.WriteLine($"BULUNAN: {kaynak.Ad} - İdeal Süre: {kaynak.TeslimSuresi()} gün");
                            Console.Write("Kaç gün sizde kaldı?: ");
                            if (double.TryParse(Console.ReadLine(), out double gun))
                            {
                                kaynak.AlinanSure = gun;
                                double ceza = kaynak.CezaHesapla();
                                Console.WriteLine(ceza > 0 ? $"GEÇ İADE! Ceza: {ceza} TL" : "Zamanında teslim.");

                                string kullaniciAdi = "Bilinmeyen";
                                if (yonetim.Kullanicilar.Count > 0)
                                {
                                    var son = yonetim.Kullanicilar.Last();
                                    son.OkunanGecmisi.Add(isbn!);
                                    kullaniciAdi = son.Ad!;
                                    Console.WriteLine($"Kullanıcı {kullaniciAdi} geçmişine eklendi.");
                                }
                                yonetim.IslemKaydet($"İADE: {kaynak.Ad} - {kullaniciAdi}");
                            }
                        }
                        else Console.WriteLine("Kaynak bulunamadı.");
                        break;

                    case "4":
                        if (yonetim.Kullanicilar.Count > 0) yonetim.OneriYap(yonetim.Kullanicilar.Last());
                        else Console.WriteLine("Önce üye olmalısınız.");
                        break;

                    case "5":
                        yonetim.MasaustuneListeyiKaydet();
                        break;

                    case "6":
                        Console.Write("ISBN: ");
                        var bulunan = yonetim[Console.ReadLine()!];
                        if (bulunan != null) { bulunan.OzetGoster(); bulunan.YorumlariListele(); }
                        else Console.WriteLine("Bulunamadı.");
                        break;

                    case "7":
                        Console.WriteLine("\n--- YORUM YAPMA EKRANI ---");
                        Console.Write("Kullanıcı Adınız (Sistemdeki adınız): ");
                        string? girilenAd = Console.ReadLine();
                        var aktifUye = yonetim.Kullanicilar.FirstOrDefault(u => u.Ad!.Equals(girilenAd, StringComparison.OrdinalIgnoreCase));

                        if (aktifUye == null) { Console.WriteLine("Bu isimde bir üye bulunamadı! Önce kayıt olun."); break; }

                        Console.Write("Yorum yapılacak Kitap ISBN: ");
                        string? yIsbn = Console.ReadLine();

                        Console.Write("Yorumunuz: ");
                        string? yorum = Console.ReadLine();

                        yonetim.YorumYapZinciri(aktifUye, yIsbn!, yorum!);
                        break;
                        
                    case "0": return;
                    default: Console.WriteLine("Hatalı seçim."); break;
                }
            }
        }
    }
}