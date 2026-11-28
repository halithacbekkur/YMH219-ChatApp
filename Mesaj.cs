using System;

namespace YMH219_ChatApp
{
    /// <summary>
    /// Sohbet mesajını temsil eder. Ağ üzerinden gönderilir.
    /// Protokol: TIP|GÖNDERİCİ|İÇERİK  (satır sonu \n)
    /// </summary>
    public class Mesaj
    {
        public MesajTipi Tip { get; }
        public string Gonderen { get; }
        public string Icerik { get; }
        public DateTime Zaman { get; }

        public Mesaj(MesajTipi tip, string gonderen, string icerik)
        {
            Tip = tip;
            Gonderen = gonderen;
            Icerik = icerik;
            Zaman = DateTime.Now;
        }

        /// <summary>
        /// Ağ üzerinden gönderilecek satır formatı.
        /// </summary>
        public string Paketle()
            => $"{(int)Tip}|{Gonderen}|{Icerik}";

        /// <summary>
        /// Ağdan gelen satırı parse eder.
        /// </summary>
        public static Mesaj? Coz(string satir)
        {
            if (string.IsNullOrEmpty(satir)) return null;
            var parca = satir.Split('|', 3);
            if (parca.Length < 3) return null;
            if (!int.TryParse(parca[0], out int tipNo)) return null;
            return new Mesaj((MesajTipi)tipNo, parca[1], parca[2]);
        }

        /// <summary>
        /// Kullanıcıya gösterilecek biçimlendirilmiş satır.
        /// </summary>
        public string Goster()
        {
            return Tip switch
            {
                MesajTipi.Normal   => $"[{Zaman:HH:mm:ss}] {Gonderen}: {Icerik}",
                MesajTipi.Sistem   => $"[{Zaman:HH:mm:ss}] ⚙ {Icerik}",
                MesajTipi.Katilim  => $"[{Zaman:HH:mm:ss}] ➕ {Gonderen} sohbete katıldı",
                MesajTipi.Ayrilma  => $"[{Zaman:HH:mm:ss}] ➖ {Gonderen} sohbetten ayrıldı",
                MesajTipi.OzelMesaj => $"[{Zaman:HH:mm:ss}] 🔒 {Gonderen} (özel): {Icerik}",
                _ => $"[{Zaman:HH:mm:ss}] {Icerik}"
            };
        }
    }

    public enum MesajTipi
    {
        Normal   = 0,
        Sistem   = 1,
        Katilim  = 2,
        Ayrilma  = 3,
        OzelMesaj = 4,
        KullaniciListesi = 5,  // İçerik: virgülle ayrılmış kullanıcı adları
        AdAtandi = 6           // Sunucu → istemci: kesinleşen kullanıcı adı
    }
}
