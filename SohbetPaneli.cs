using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace YMH219_ChatApp
{
    /// <summary>
    /// Mesajları balon şeklinde çizen, kaydırılabilir özel sohbet paneli (GDI+).
    /// Kendi mesajlarımız sağda (mor), diğerleri solda (gri), sistem mesajları ortada.
    /// </summary>
    public class SohbetPaneli : Panel
    {
        private record Oge(Mesaj Mesaj, bool Kendi);

        private readonly List<Oge> _ogeler = new();
        private readonly List<Rectangle> _yerlesim = new();
        private int _toplamYukseklik;

        private readonly Font _metinFont  = new("Segoe UI", 10f);
        private readonly Font _adFont     = new("Segoe UI", 8.5f, FontStyle.Bold);
        private readonly Font _zamanFont  = new("Segoe UI", 7.5f);
        private readonly Font _sistemFont = new("Segoe UI", 8.5f, FontStyle.Italic);
        private readonly Font _avatarFont = new("Segoe UI", 10f, FontStyle.Bold);

        public static readonly Color ArkaPlan   = Color.FromArgb(17, 17, 23);
        private static readonly Color KendiBalon = Color.FromArgb(99, 102, 241);
        private static readonly Color DigerBalon = Color.FromArgb(39, 39, 52);
        private static readonly Color SistemRenk = Color.FromArgb(120, 120, 150);
        private static readonly Color Yazi       = Color.FromArgb(235, 235, 250);

        private const int Bosluk = 10, Ic = 10, Avatar = 32;

        public SohbetPaneli()
        {
            DoubleBuffered = true;
            AutoScroll = true;
            BackColor = ArkaPlan;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public int MesajSayisi => _ogeler.Count;

        public void Ekle(Mesaj m, bool kendi)
        {
            _ogeler.Add(new Oge(m, kendi));
            Yerlestir();
            AutoScrollPosition = new Point(0, _toplamYukseklik);   // en alta kaydır
            Invalidate();
        }

        public void Temizle()
        {
            _ogeler.Clear();
            Yerlestir();
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Yerlestir();
            Invalidate();
        }

        protected override void OnScroll(ScrollEventArgs se) { base.OnScroll(se); Invalidate(); }
        protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); Invalidate(); }

        private int MaksBalonGenisligi => Math.Max(160, (int)(ClientSize.Width * 0.62));

        /// <summary>Her mesajın dikdörtgenini hesaplar.</summary>
        private void Yerlestir()
        {
            _yerlesim.Clear();
            int y = Bosluk;
            int w = ClientSize.Width;
            foreach (var o in _ogeler)
            {
                if (o.Mesaj.Tip != MesajTipi.Normal)
                {
                    var sz = TextRenderer.MeasureText(o.Mesaj.Goster(), _sistemFont);
                    var r = new Rectangle((w - sz.Width) / 2 - 12, y, sz.Width + 24, sz.Height + 8);
                    _yerlesim.Add(r);
                    y += r.Height + Bosluk;
                    continue;
                }

                var metin = TextRenderer.MeasureText(o.Mesaj.Icerik, _metinFont,
                    new Size(MaksBalonGenisligi - 2 * Ic, int.MaxValue), TextFormatFlags.WordBreak);
                var ad = TextRenderer.MeasureText(o.Mesaj.Gonderen, _adFont);
                int bw = Math.Max(metin.Width, ad.Width + 50) + 2 * Ic;
                bw = Math.Min(bw, MaksBalonGenisligi);
                int bh = metin.Height + (o.Kendi ? 0 : ad.Height) + 2 * Ic + 12;
                int x = o.Kendi ? w - bw - Bosluk - 6 : Bosluk + Avatar + 8;
                var rect = new Rectangle(x, y, bw, bh);
                _yerlesim.Add(rect);
                y += bh + Bosluk;
            }
            _toplamYukseklik = y;
            AutoScrollMinSize = new Size(0, y);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(ArkaPlan);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            // Not: TextRenderer (GDI) Graphics.TranslateTransform'u dikkate almaz,
            // bu yüzden kaydırma ofseti her dikdörtgene elle uygulanır.
            int oy = AutoScrollPosition.Y;

            if (_ogeler.Count == 0)
            {
                TextRenderer.DrawText(g, "Henüz mesaj yok.\nSunucu başlatın veya bir sunucuya bağlanın.",
                    _sistemFont, ClientRectangle, SistemRenk,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                return;
            }

            for (int i = 0; i < _ogeler.Count; i++)
            {
                var r = _yerlesim[i];
                r.Offset(0, oy);
                if (r.Bottom < 0 || r.Top > ClientSize.Height) continue;   // ekranda değil
                var o = _ogeler[i];

                if (o.Mesaj.Tip != MesajTipi.Normal)
                {
                    using var yol = Yuvarlak(r, r.Height / 2);
                    using var f = new SolidBrush(Color.FromArgb(28, 28, 38));
                    g.FillPath(f, yol);
                    TextRenderer.DrawText(g, o.Mesaj.Goster(), _sistemFont, r, SistemRenk,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    continue;
                }

                // Avatar (yalnız başkalarının mesajında)
                if (!o.Kendi)
                {
                    var av = new Rectangle(Bosluk, r.Bottom - Avatar, Avatar, Avatar);
                    using var ab = new SolidBrush(AvatarRengi(o.Mesaj.Gonderen));
                    g.FillEllipse(ab, av);
                    string harf = o.Mesaj.Gonderen.Length > 0 ? o.Mesaj.Gonderen[..1].ToUpper() : "?";
                    TextRenderer.DrawText(g, harf, _avatarFont, av, Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }

                // Balon
                using (var yol = Yuvarlak(r, 14))
                using (var b = new SolidBrush(o.Kendi ? KendiBalon : DigerBalon))
                    g.FillPath(b, yol);

                int ty = r.Y + Ic;
                if (!o.Kendi)
                {
                    TextRenderer.DrawText(g, o.Mesaj.Gonderen, _adFont, new Point(r.X + Ic, ty), AvatarRengi(o.Mesaj.Gonderen));
                    ty += _adFont.Height + 2;
                }
                var metinR = new Rectangle(r.X + Ic, ty, r.Width - 2 * Ic, r.Bottom - ty - 14);
                TextRenderer.DrawText(g, o.Mesaj.Icerik, _metinFont, metinR, Yazi, TextFormatFlags.WordBreak);

                string zaman = o.Mesaj.Zaman.ToString("HH:mm");
                var zs = TextRenderer.MeasureText(zaman, _zamanFont);
                TextRenderer.DrawText(g, zaman, _zamanFont, new Point(r.Right - zs.Width - 6, r.Bottom - zs.Height - 3),
                    o.Kendi ? Color.FromArgb(200, 200, 255) : SistemRenk);
            }
        }

        /// <summary>İsme göre sabit, canlı bir renk üretir.</summary>
        public static Color AvatarRengi(string ad)
        {
            Color[] palet =
            {
                Color.FromArgb(244, 114, 182), Color.FromArgb(52, 211, 153), Color.FromArgb(251, 191, 36),
                Color.FromArgb(96, 165, 250),  Color.FromArgb(248, 113, 113), Color.FromArgb(167, 139, 250),
                Color.FromArgb(45, 212, 191),  Color.FromArgb(251, 146, 60)
            };
            int h = 0;
            foreach (char c in ad) h = h * 31 + c;
            return palet[Math.Abs(h) % palet.Length];
        }

        public static GraphicsPath Yuvarlak(Rectangle r, int yaricap)
        {
            int d = Math.Max(1, Math.Min(yaricap * 2, Math.Min(r.Width, r.Height)));
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _metinFont.Dispose(); _adFont.Dispose(); _zamanFont.Dispose();
                _sistemFont.Dispose(); _avatarFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
