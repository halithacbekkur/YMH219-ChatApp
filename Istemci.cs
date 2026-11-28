using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace YMH219_ChatApp
{
    /// <summary>
    /// TcpClient tabanlı sohbet istemcisi.
    /// </summary>
    public class Istemci
    {
        private TcpClient? _tcp;
        private StreamReader? _okuyucu;
        private StreamWriter? _yazici;
        private CancellationTokenSource? _iptal;

        public bool Bagli { get; private set; }
        public string KullaniciAdi { get; private set; } = "";

        public event Action<Mesaj>? MesajAlindi;
        public event Action<IReadOnlyList<string>>? KullanicilarDegisti;
        public event Action<string>? BaglantiKoptu;
        public event Action<string>? AdAtandi;

        public async Task BaglanAsync(string sunucu, int port, string kullaniciAdi, int zamanAsimiMs = 5000)
        {
            if (Bagli) throw new InvalidOperationException("Zaten bağlı.");
            if (string.IsNullOrWhiteSpace(kullaniciAdi)) throw new ArgumentException("Kullanıcı adı boş olamaz.");
            if (string.IsNullOrWhiteSpace(sunucu)) throw new ArgumentException("Sunucu adresi boş olamaz.");

            _tcp = new TcpClient();
            using (var zaman = new CancellationTokenSource(zamanAsimiMs))
            {
                try { await _tcp.ConnectAsync(sunucu, port, zaman.Token); }
                catch (OperationCanceledException)
                {
                    _tcp.Dispose();
                    throw new TimeoutException($"{sunucu}:{port} adresine bağlantı zaman aşımına uğradı.");
                }
            }

            var akis = _tcp.GetStream();
            _okuyucu = new StreamReader(akis, new UTF8Encoding(false));
            _yazici = new StreamWriter(akis, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
            KullaniciAdi = kullaniciAdi.Trim();
            Bagli = true;
            _iptal = new CancellationTokenSource();

            await _yazici.WriteLineAsync(new Mesaj(MesajTipi.Katilim, KullaniciAdi, "").Paketle());
            _ = OkumaDongusuAsync(_iptal.Token);
        }

        public async Task GonderAsync(string icerik)
        {
            if (!Bagli || _yazici == null) throw new InvalidOperationException("Sunucuya bağlı değilsiniz.");
            if (string.IsNullOrWhiteSpace(icerik)) return;
            // Satır sonlarını tek satıra indir (protokol satır tabanlı)
            icerik = icerik.Replace("\r", " ").Replace("\n", " ");
            await _yazici.WriteLineAsync(new Mesaj(MesajTipi.Normal, KullaniciAdi, icerik).Paketle());
        }

        public void BaglantiyiKes() => Kapat("Bağlantı kesildi.");

        private async Task OkumaDongusuAsync(CancellationToken ct)
        {
            string neden = "Sunucu bağlantıyı kapattı.";
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    string? satir = await _okuyucu!.ReadLineAsync(ct);
                    if (satir == null) break;
                    var m = Mesaj.Coz(satir);
                    if (m == null) continue;

                    if (m.Tip == MesajTipi.KullaniciListesi)
                    {
                        var liste = m.Icerik.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
                        KullanicilarDegisti?.Invoke(liste);
                    }
                    else if (m.Tip == MesajTipi.AdAtandi)
                    {
                        KullaniciAdi = m.Icerik;   // ör. "Ali" doluysa "Ali2"
                        AdAtandi?.Invoke(KullaniciAdi);
                    }
                    else
                    {
                        MesajAlindi?.Invoke(m);
                    }
                }
            }
            catch (OperationCanceledException) { return; }
            catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
            {
                neden = "Sunucu ile bağlantı koptu.";
            }
            Kapat(neden);
        }

        private void Kapat(string neden)
        {
            if (!Bagli) return;
            Bagli = false;
            _iptal?.Cancel();
            try { _tcp?.Close(); } catch { }
            BaglantiKoptu?.Invoke(neden);
        }
    }
}
