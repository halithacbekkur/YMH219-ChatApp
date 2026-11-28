using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace YMH219_ChatApp
{
    public partial class Form1 : Form
    {
        // ── Mantık ──────────────────────────────────────────────────
        private Sunucu? _sunucu;
        private Istemci? _istemci;
        private bool _sunucuModu = false;

        // ── Renkler ─────────────────────────────────────────────────
        private static readonly Color Arka     = Color.FromArgb(17, 17, 23);
        private static readonly Color Yan      = Color.FromArgb(24, 24, 32);
        private static readonly Color Kutu     = Color.FromArgb(36, 36, 48);
        private static readonly Color Cizgi    = Color.FromArgb(48, 48, 64);
        private static readonly Color Vurgu    = Color.FromArgb(99, 102, 241);
        private static readonly Color Yesil    = Color.FromArgb(52, 211, 153);
        private static readonly Color Kirmizi  = Color.FromArgb(248, 113, 113);
        private static readonly Color Sari     = Color.FromArgb(251, 191, 36);
        private static readonly Color Yazi     = Color.FromArgb(235, 235, 250);
        private static readonly Color Soluk    = Color.FromArgb(130, 130, 160);

        // ── Kontroller ──────────────────────────────────────────────
        private Button _modIstemciBtn = null!, _modSunucuBtn = null!;
        private Label _adEtiket = null!, _ipEtiket = null!;
        private TextBox _adTxt = null!, _ipTxt = null!, _portTxt = null!;
        private Button _baglanBtn = null!, _kesBtn = null!;
        private Label _durumNokta = null!, _durumYazi = null!, _yerelIpLbl = null!;
        private ListBox _kullaniciListesi = null!;
        private Label _cevrimiciBaslik = null!;
        private Label _odaBaslik = null!, _odaAlt = null!;
        private SohbetPaneli _sohbet = null!;
        private TextBox _mesajTxt = null!;
        private Button _gonderBtn = null!;

        public Form1()
        {
            InitUI();
            ModAyarla(false);
            DurumGuncelle();
        }

        // ════════════════════════════════════════════════════════════
        //  ARAYÜZ
        // ════════════════════════════════════════════════════════════
        private void InitUI()
        {
            Text = "YMH219 Chat — TCP Sohbet";
            Size = new Size(1080, 680);
            MinimumSize = new Size(860, 520);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Arka;
            ForeColor = Yazi;
            Font = new Font("Segoe UI", 9.5f);

            // ── SOL PANEL: bağlantı ────────────────────────────────
            var sol = new Panel { Dock = DockStyle.Left, Width = 260, BackColor = Yan, Padding = new Padding(18) };

            var logo = new Label
            {
                Text = "💬  YMH219 Chat", Font = new Font("Segoe UI", 15f, FontStyle.Bold),
                ForeColor = Yazi, AutoSize = true, Location = new Point(18, 18)
            };
            var altLogo = new Label
            {
                Text = "TCP istemci–sunucu sohbeti", ForeColor = Soluk, AutoSize = true,
                Location = new Point(20, 52), Font = new Font("Segoe UI", 8.5f)
            };

            // Mod seçici (segmented control)
            var modPanel = new Panel { Location = new Point(18, 86), Size = new Size(224, 36), BackColor = Kutu };
            _modIstemciBtn = SegmentBtn("İstemci", new Point(3, 3));
            _modSunucuBtn  = SegmentBtn("Sunucu", new Point(113, 3));
            _modIstemciBtn.Click += (_, _) => ModAyarla(false);
            _modSunucuBtn.Click  += (_, _) => ModAyarla(true);
            modPanel.Controls.AddRange(new Control[] { _modIstemciBtn, _modSunucuBtn });

            int y = 138;
            _adEtiket = AlanEtiketi("KULLANICI ADI", y);
            _adTxt = Girdi(Environment.UserName, y + 18);
            y += 62;
            _ipEtiket = AlanEtiketi("SUNUCU ADRESİ", y);
            _ipTxt = Girdi("127.0.0.1", y + 18);
            y += 62;
            var portEtiket = AlanEtiketi("PORT", y);
            _portTxt = Girdi("5000", y + 18);
            y += 64;

            _baglanBtn = AnaBtn("Bağlan", Vurgu, Color.White, new Point(18, y));
            _baglanBtn.Click += async (_, _) => await BaglanVeyaBaslatAsync();
            y += 46;
            _kesBtn = AnaBtn("Bağlantıyı Kes", Kutu, Soluk, new Point(18, y));
            _kesBtn.Click += (_, _) => Kes();
            y += 54;

            _durumNokta = new Label { Text = "●", ForeColor = Kirmizi, AutoSize = true, Location = new Point(18, y), Font = new Font("Segoe UI", 11f) };
            _durumYazi  = new Label { Text = "Bağlı değil", ForeColor = Soluk, AutoSize = true, Location = new Point(38, y + 3) };
            _yerelIpLbl = new Label
            {
                Text = "", ForeColor = Soluk, AutoSize = false, Size = new Size(224, 40),
                Location = new Point(18, y + 26), Font = new Font("Segoe UI", 8.5f)
            };

            var imza = new Label
            {
                Text = "Halid Hacbekkur · 250541608", ForeColor = Color.FromArgb(80, 80, 105),
                Dock = DockStyle.Bottom, Height = 20, Font = new Font("Segoe UI", 8f)
            };

            sol.Controls.AddRange(new Control[] { logo, altLogo, modPanel, _adEtiket, _adTxt, _ipEtiket, _ipTxt,
                portEtiket, _portTxt, _baglanBtn, _kesBtn, _durumNokta, _durumYazi, _yerelIpLbl, imza });

            // ── SAĞ PANEL: çevrimiçi kullanıcılar ───────────────────
            var sag = new Panel { Dock = DockStyle.Right, Width = 210, BackColor = Yan, Padding = new Padding(14, 18, 14, 14) };
            _cevrimiciBaslik = new Label
            {
                Text = "ÇEVRİMİÇİ — 0", Dock = DockStyle.Top, Height = 28, ForeColor = Soluk,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            _kullaniciListesi = new ListBox
            {
                Dock = DockStyle.Fill, BackColor = Yan, ForeColor = Yazi, BorderStyle = BorderStyle.None,
                DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 40, IntegralHeight = false, SelectionMode = SelectionMode.None
            };
            _kullaniciListesi.DrawItem += KullaniciCiz;
            sag.Controls.Add(_kullaniciListesi);
            sag.Controls.Add(_cevrimiciBaslik);

            // ── ORTA: başlık + sohbet + mesaj kutusu ────────────────
            var orta = new Panel { Dock = DockStyle.Fill, BackColor = Arka };

            var ust = new Panel { Dock = DockStyle.Top, Height = 62, BackColor = Arka };
            _odaBaslik = new Label { Text = "# genel", Font = new Font("Segoe UI", 13f, FontStyle.Bold), ForeColor = Yazi, AutoSize = true, Location = new Point(20, 10) };
            _odaAlt = new Label { Text = "Bağlantı bekleniyor", ForeColor = Soluk, AutoSize = true, Location = new Point(22, 36), Font = new Font("Segoe UI", 8.5f) };
            var ustCizgi = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Cizgi };
            ust.Controls.AddRange(new Control[] { _odaBaslik, _odaAlt, ustCizgi });

            var alt = new Panel { Dock = DockStyle.Bottom, Height = 70, BackColor = Arka, Padding = new Padding(16, 12, 16, 14) };
            var girisKutu = new Panel { Dock = DockStyle.Fill, BackColor = Kutu, Padding = new Padding(14, 11, 6, 6) };
            _mesajTxt = new TextBox
            {
                Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, BackColor = Kutu, ForeColor = Yazi,
                Font = new Font("Segoe UI", 10.5f), PlaceholderText = "Mesaj yazın ve Enter'a basın...", MaxLength = 1000
            };
            _mesajTxt.KeyDown += async (_, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await GonderAsync(); }
            };
            _gonderBtn = new Button
            {
                Text = "Gönder ➤", Dock = DockStyle.Right, Width = 96, FlatStyle = FlatStyle.Flat, BackColor = Vurgu,
                ForeColor = Color.White, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Cursor = Cursors.Hand
            };
            _gonderBtn.FlatAppearance.BorderSize = 0;
            _gonderBtn.Click += async (_, _) => await GonderAsync();
            girisKutu.Controls.Add(_mesajTxt);
            girisKutu.Controls.Add(_gonderBtn);
            alt.Controls.Add(girisKutu);

            _sohbet = new SohbetPaneli { Dock = DockStyle.Fill };

            orta.Controls.Add(_sohbet);
            orta.Controls.Add(alt);
            orta.Controls.Add(ust);

            Controls.Add(orta);
            Controls.Add(sag);
            Controls.Add(sol);

            FormClosing += (_, _) => { _istemci?.BaglantiyiKes(); _sunucu?.Durdur(); };
        }

        // ── Kontrol üreticileri ─────────────────────────────────────
        private Button SegmentBtn(string t, Point p)
        {
            var b = new Button
            {
                Text = t, Location = p, Size = new Size(108, 30), FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold), Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private static Label AlanEtiketi(string t, int y) => new()
        {
            Text = t, ForeColor = Soluk, AutoSize = true, Location = new Point(18, y),
            Font = new Font("Segoe UI", 7.5f, FontStyle.Bold)
        };

        private static TextBox Girdi(string t, int y) => new()
        {
            Text = t, Location = new Point(18, y), Width = 224, BackColor = Kutu, ForeColor = Yazi,
            BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 10.5f)
        };

        private static Button AnaBtn(string t, Color bg, Color fg, Point p)
        {
            var b = new Button
            {
                Text = t, Location = p, Size = new Size(224, 38), BackColor = bg, ForeColor = fg,
                FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private void KullaniciCiz(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var bg = new SolidBrush(Yan)) g.FillRectangle(bg, e.Bounds);

            string ad = _kullaniciListesi.Items[e.Index]?.ToString() ?? "";
            bool ben = ad == AktifKullaniciAdi;
            var av = new Rectangle(e.Bounds.X + 2, e.Bounds.Y + 5, 30, 30);
            using (var ab = new SolidBrush(SohbetPaneli.AvatarRengi(ad))) g.FillEllipse(ab, av);
            TextRenderer.DrawText(g, ad[..1].ToUpper(), new Font("Segoe UI", 9.5f, FontStyle.Bold), av, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            // çevrimiçi noktası
            using (var cerceve = new SolidBrush(Yan)) g.FillEllipse(cerceve, av.Right - 11, av.Bottom - 11, 12, 12);
            using (var yb = new SolidBrush(Yesil)) g.FillEllipse(yb, av.Right - 9, av.Bottom - 9, 8, 8);

            TextRenderer.DrawText(g, ben ? $"{ad} (sen)" : ad, Font, new Point(av.Right + 10, e.Bounds.Y + 11), ben ? Yazi : Color.FromArgb(200, 200, 220));
        }

        // ════════════════════════════════════════════════════════════
        //  DURUM
        // ════════════════════════════════════════════════════════════
        private bool Aktif => _sunucuModu ? _sunucu?.Calisiyor == true : _istemci?.Bagli == true;
        private string AktifKullaniciAdi => _sunucuModu ? Sunucu.SunucuAdi : _istemci?.KullaniciAdi ?? "";

        private void ModAyarla(bool sunucu)
        {
            if (Aktif) { MessageBox.Show("Mod değiştirmek için önce bağlantıyı kesin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            _sunucuModu = sunucu;
            SegmentStil(_modIstemciBtn, !sunucu);
            SegmentStil(_modSunucuBtn, sunucu);
            _adEtiket.Visible = _adTxt.Visible = !sunucu;
            _ipEtiket.Visible = _ipTxt.Visible = !sunucu;
            _baglanBtn.Text = sunucu ? "Sunucuyu Başlat" : "Bağlan";
            _kesBtn.Text = sunucu ? "Sunucuyu Durdur" : "Bağlantıyı Kes";
            _yerelIpLbl.Text = sunucu ? $"Yerel IP: {YerelIp()}\nİstemciler bu adrese bağlanır." : "";
        }

        private static void SegmentStil(Button b, bool secili)
        {
            b.BackColor = secili ? Vurgu : Kutu;
            b.ForeColor = secili ? Color.White : Soluk;
        }

        private void DurumGuncelle()
        {
            bool aktif = Aktif;
            _baglanBtn.Enabled = !aktif;
            _baglanBtn.BackColor = aktif ? Kutu : Vurgu;
            _kesBtn.Enabled = aktif;
            _kesBtn.BackColor = aktif ? Color.FromArgb(70, 30, 40) : Kutu;
            _kesBtn.ForeColor = aktif ? Kirmizi : Soluk;
            _adTxt.Enabled = _ipTxt.Enabled = _portTxt.Enabled = !aktif;
            _mesajTxt.Enabled = _gonderBtn.Enabled = aktif;
            _gonderBtn.BackColor = aktif ? Vurgu : Kutu;

            if (!aktif)
            {
                _durumNokta.ForeColor = Kirmizi;
                _durumYazi.Text = _sunucuModu ? "Sunucu kapalı" : "Bağlı değil";
                _odaAlt.Text = "Bağlantı bekleniyor";
                KullanicilariGoster(Array.Empty<string>());
            }
            else if (_sunucuModu)
            {
                _durumNokta.ForeColor = Yesil;
                _durumYazi.Text = $"Sunucu çalışıyor · port {_sunucu!.Port}";
                _odaAlt.Text = $"Sunucu modu · {YerelIp()}:{_sunucu.Port}";
            }
            else
            {
                _durumNokta.ForeColor = Yesil;
                _durumYazi.Text = $"Bağlı · {_istemci!.KullaniciAdi}";
                _odaAlt.Text = $"{_ipTxt.Text}:{_portTxt.Text} sunucusuna bağlı";
            }
        }

        private void KullanicilariGoster(IReadOnlyList<string> liste)
        {
            _kullaniciListesi.BeginUpdate();
            _kullaniciListesi.Items.Clear();
            if (_sunucuModu && Aktif) _kullaniciListesi.Items.Add(Sunucu.SunucuAdi);
            foreach (var k in liste) _kullaniciListesi.Items.Add(k);
            _kullaniciListesi.EndUpdate();
            _cevrimiciBaslik.Text = $"ÇEVRİMİÇİ — {_kullaniciListesi.Items.Count}";
        }

        /// <summary>Arka plan iş parçacığından gelen olayları UI thread'ine taşır.</summary>
        private void UI(Action a)
        {
            if (IsDisposed || Disposing) return;
            if (InvokeRequired) BeginInvoke(a); else a();
        }

        private void SistemMesaji(string metin) => _sohbet.Ekle(new Mesaj(MesajTipi.Sistem, "", metin), false);

        // ════════════════════════════════════════════════════════════
        //  EYLEMLER
        // ════════════════════════════════════════════════════════════
        private async Task BaglanVeyaBaslatAsync()
        {
            if (!int.TryParse(_portTxt.Text.Trim(), out int port) || port < 1 || port > 65535)
            {
                Hata("Port 1 ile 65535 arasında bir sayı olmalıdır.");
                _portTxt.Focus();
                return;
            }

            if (_sunucuModu) SunucuyuBaslat(port);
            else await IstemciBaglanAsync(port);
        }

        private void SunucuyuBaslat(int port)
        {
            _sunucu = new Sunucu();
            _sunucu.MesajAlindi += m => UI(() => _sohbet.Ekle(m, m.Gonderen == Sunucu.SunucuAdi));
            _sunucu.KullanicilarDegisti += l => UI(() => KullanicilariGoster(l));
            _sunucu.Log += s => UI(() => SistemMesaji(s));
            try
            {
                _sunucu.Baslat(port);
                KullanicilariGoster(Array.Empty<string>());
                _mesajTxt.Focus();
            }
            catch (SocketException ex)
            {
                _sunucu = null;
                Hata(ex.SocketErrorCode == SocketError.AddressAlreadyInUse
                    ? $"{port} portu başka bir uygulama tarafından kullanılıyor. Farklı bir port deneyin."
                    : $"Sunucu başlatılamadı: {ex.Message}");
            }
            DurumGuncelle();
        }

        private async Task IstemciBaglanAsync(int port)
        {
            string ad = _adTxt.Text.Trim();
            if (ad.Length == 0) { Hata("Lütfen bir kullanıcı adı girin."); _adTxt.Focus(); return; }
            if (ad.Length > 20) { Hata("Kullanıcı adı en fazla 20 karakter olabilir."); return; }

            _istemci = new Istemci();
            _istemci.MesajAlindi += m => UI(() => _sohbet.Ekle(m, m.Gonderen == _istemci?.KullaniciAdi));
            _istemci.KullanicilarDegisti += l => UI(() => KullanicilariGoster(l));
            _istemci.AdAtandi += s => UI(() =>
            {
                if (!string.Equals(s, ad, StringComparison.Ordinal))
                    SistemMesaji($"'{ad}' adı kullanımda olduğu için adınız '{s}' olarak ayarlandı.");
                DurumGuncelle();
            });
            _istemci.BaglantiKoptu += neden => UI(() => { SistemMesaji(neden); DurumGuncelle(); });

            _baglanBtn.Enabled = false;
            _baglanBtn.Text = "Bağlanıyor...";
            try
            {
                await _istemci.BaglanAsync(_ipTxt.Text.Trim(), port, ad);
                SistemMesaji($"{_ipTxt.Text.Trim()}:{port} sunucusuna bağlandınız.");
                _mesajTxt.Focus();
            }
            catch (TimeoutException ex) { Hata(ex.Message); }
            catch (SocketException ex)
            {
                Hata(ex.SocketErrorCode switch
                {
                    SocketError.ConnectionRefused => "Sunucu bağlantıyı reddetti. Sunucunun çalıştığından ve port numarasının doğru olduğundan emin olun.",
                    SocketError.HostNotFound or SocketError.NoData => "Sunucu adresi bulunamadı. IP adresini kontrol edin.",
                    _ => $"Bağlantı hatası: {ex.Message}"
                });
            }
            catch (Exception ex) { Hata($"Bağlanılamadı: {ex.Message}"); }
            finally
            {
                _baglanBtn.Text = "Bağlan";
                DurumGuncelle();
            }
        }

        private void Kes()
        {
            if (_sunucuModu) { _sunucu?.Durdur(); SistemMesaji("Sunucu durduruldu."); }
            else _istemci?.BaglantiyiKes();
            DurumGuncelle();
        }

        private async Task GonderAsync()
        {
            string metin = _mesajTxt.Text.Trim();
            if (metin.Length == 0 || !Aktif) return;
            _mesajTxt.Clear();
            try
            {
                if (_sunucuModu) await _sunucu!.SunucuMesajiGonderAsync(metin);
                else await _istemci!.GonderAsync(metin);
            }
            catch (Exception ex)
            {
                Hata($"Mesaj gönderilemedi: {ex.Message}");
                DurumGuncelle();
            }
        }

        private static void Hata(string mesaj) =>
            MessageBox.Show(mesaj, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        private static string YerelIp()
        {
            try
            {
                return Dns.GetHostEntry(Dns.GetHostName()).AddressList
                    .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a))
                    ?.ToString() ?? "127.0.0.1";
            }
            catch { return "127.0.0.1"; }
        }
    }
}
