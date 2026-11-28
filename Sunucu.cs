using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace YMH219_ChatApp
{
    /// <summary>
    /// Sunucuya bağlı tek bir istemciyi temsil eder.
    /// </summary>
    internal class BagliIstemci
    {
        public TcpClient Tcp { get; }
        public StreamReader Okuyucu { get; }
        public StreamWriter Yazici { get; }
        public string KullaniciAdi { get; set; } = "";
        public string Adres { get; }
        private readonly SemaphoreSlim _yazmaKilidi = new(1, 1);

        public BagliIstemci(TcpClient tcp)
        {
            Tcp = tcp;
            var akis = tcp.GetStream();
            Okuyucu = new StreamReader(akis, new UTF8Encoding(false));
            Yazici = new StreamWriter(akis, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
            Adres = tcp.Client.RemoteEndPoint?.ToString() ?? "?";
        }

        public async Task GonderAsync(string satir)
        {
            await _yazmaKilidi.WaitAsync();
            try { await Yazici.WriteLineAsync(satir); }
            finally { _yazmaKilidi.Release(); }
        }

        public void Kapat()
        {
            try { Tcp.Close(); } catch { /* yoksay */ }
        }
    }

    /// <summary>
    /// TcpListener tabanlı sohbet sunucusu. Birden fazla istemciyi async olarak yönetir.
    /// </summary>
    public class Sunucu
    {
        public const string SunucuAdi = "Sunucu";

        private TcpListener? _dinleyici;
        private CancellationTokenSource? _iptal;
        private readonly ConcurrentDictionary<BagliIstemci, byte> _istemciler = new();

        public bool Calisiyor { get; private set; }
        public int Port { get; private set; }

        public event Action<Mesaj>? MesajAlindi;
        public event Action<IReadOnlyList<string>>? KullanicilarDegisti;
        public event Action<string>? Log;

        public IReadOnlyList<string> Kullanicilar =>
            _istemciler.Keys.Where(i => i.KullaniciAdi != "")
                            .Select(i => i.KullaniciAdi).OrderBy(x => x).ToList();

        public void Baslat(int port)
        {
            if (Calisiyor) throw new InvalidOperationException("Sunucu zaten çalışıyor.");
            if (port < 1 || port > 65535) throw new ArgumentOutOfRangeException(nameof(port), "Port 1-65535 arasında olmalı.");

            _dinleyici = new TcpListener(IPAddress.Any, port);
            _dinleyici.Start();               // port doluysa SocketException fırlatır
            _iptal = new CancellationTokenSource();
            Port = port;
            Calisiyor = true;
            Log?.Invoke($"Sunucu {port} portunda başlatıldı.");
            _ = KabulDongusuAsync(_iptal.Token);
        }

        public void Durdur()
        {
            if (!Calisiyor) return;
            Calisiyor = false;
            _iptal?.Cancel();
            try { _dinleyici?.Stop(); } catch { }
            foreach (var i in _istemciler.Keys) i.Kapat();
            _istemciler.Clear();
            KullanicilarDegisti?.Invoke(Kullanicilar);
            Log?.Invoke("Sunucu durduruldu.");
        }

        private async Task KabulDongusuAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                TcpClient tcp;
                try { tcp = await _dinleyici!.AcceptTcpClientAsync(ct); }
                catch { break; }   // durdurulduğunda

                var istemci = new BagliIstemci(tcp);
                _istemciler.TryAdd(istemci, 0);
                Log?.Invoke($"Yeni bağlantı: {istemci.Adres}");
                _ = IstemciDongusuAsync(istemci, ct);
            }
        }

        private async Task IstemciDongusuAsync(BagliIstemci istemci, CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    string? satir = await istemci.Okuyucu.ReadLineAsync(ct);
                    if (satir == null) break;     // istemci bağlantıyı kapattı
                    var m = Mesaj.Coz(satir);
                    if (m == null) continue;

                    if (m.Tip == MesajTipi.Katilim)
                    {
                        string ad = BenzersizAd(m.Gonderen.Trim());
                        istemci.KullaniciAdi = ad;
                        await istemci.GonderAsync(new Mesaj(MesajTipi.AdAtandi, SunucuAdi, ad).Paketle());
                        var katilim = new Mesaj(MesajTipi.Katilim, ad, "");
                        MesajAlindi?.Invoke(katilim);
                        await YayinlaAsync(katilim);
                        await KullaniciListesiYayinlaAsync();
                    }
                    else if (m.Tip == MesajTipi.Normal && istemci.KullaniciAdi != "")
                    {
                        // Göndereni sunucu tarafında belirle (sahteciliği önler)
                        var gercek = new Mesaj(MesajTipi.Normal, istemci.KullaniciAdi, m.Icerik);
                        MesajAlindi?.Invoke(gercek);
                        await YayinlaAsync(gercek);
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException)
            {
                // bağlantı koptu — aşağıda temizlenir
            }
            finally
            {
                await IstemciyiCikarAsync(istemci);
            }
        }

        private async Task IstemciyiCikarAsync(BagliIstemci istemci)
        {
            if (!_istemciler.TryRemove(istemci, out _)) return;
            istemci.Kapat();
            Log?.Invoke($"Bağlantı kapandı: {istemci.Adres}");
            if (istemci.KullaniciAdi != "" && Calisiyor)
            {
                var ayrilma = new Mesaj(MesajTipi.Ayrilma, istemci.KullaniciAdi, "");
                MesajAlindi?.Invoke(ayrilma);
                await YayinlaAsync(ayrilma);
                await KullaniciListesiYayinlaAsync();
            }
        }

        /// <summary>Aynı isimde kullanıcı varsa sonuna sayı ekler.</summary>
        private string BenzersizAd(string ad)
        {
            if (string.IsNullOrWhiteSpace(ad)) ad = "Misafir";
            ad = ad.Replace("|", "").Replace(",", "");
            var mevcut = new HashSet<string>(Kullanicilar, StringComparer.OrdinalIgnoreCase) { SunucuAdi };
            if (!mevcut.Contains(ad)) return ad;
            int n = 2;
            while (mevcut.Contains($"{ad}{n}")) n++;
            return $"{ad}{n}";
        }

        /// <summary>Sunucu yöneticisinin kendi mesajı.</summary>
        public async Task SunucuMesajiGonderAsync(string icerik)
        {
            if (!Calisiyor || string.IsNullOrWhiteSpace(icerik)) return;
            var m = new Mesaj(MesajTipi.Normal, SunucuAdi, icerik);
            MesajAlindi?.Invoke(m);
            await YayinlaAsync(m);
        }

        private async Task YayinlaAsync(Mesaj m)
        {
            string paket = m.Paketle();
            foreach (var i in _istemciler.Keys.ToList())
            {
                try { await i.GonderAsync(paket); }
                catch { _ = IstemciyiCikarAsync(i); }
            }
        }

        private async Task KullaniciListesiYayinlaAsync()
        {
            var liste = Kullanicilar;
            KullanicilarDegisti?.Invoke(liste);
            await YayinlaAsync(new Mesaj(MesajTipi.KullaniciListesi, SunucuAdi, string.Join(",", liste)));
        }
    }
}
