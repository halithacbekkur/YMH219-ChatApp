# YMH219 — TCP Sohbet Uygulaması (ChatApp)

**Ders:** YMH219 Nesne Tabanlı Programlama  
**Öğrenci:** Halid Hacbekkur — 250541608

## Açıklama

`TcpListener` / `TcpClient` ve `async/await` kullanılarak yazılmış istemci–sunucu sohbet uygulamasıdır. Tek bir uygulama hem **Sunucu** hem **İstemci** modunda çalışabilir. Birden fazla istemci aynı sunucuya bağlanıp gerçek zamanlı mesajlaşabilir.

## Teknolojiler

- C# / .NET 10, Windows Forms
- `System.Net.Sockets` — `TcpListener`, `TcpClient`, `NetworkStream`
- `async/await`, `CancellationToken`, `SemaphoreSlim`, `ConcurrentDictionary`
- GDI+ ile özel çizilmiş mesaj balonları

## Özellikler

- 🔀 **Sunucu / İstemci modu** — tek uygulama, segment butonuyla geçiş
- 👤 **Kullanıcı adıyla bağlanma** — aynı isim varsa sunucu otomatik `Ali2` gibi benzersiz isim atar
- 🕒 **Zaman damgalı mesajlar**
- 💬 **Mesaj balonları** — kendi mesajların sağda (mor), diğerleri solda, avatarlı
- 🟢 **Çevrimiçi kullanıcı listesi** — sunucu ve tüm istemcilerde canlı güncellenir
- ➕➖ **Katılma / ayrılma bildirimleri**
- 📢 **Sunucu yöneticisi de mesaj gönderebilir**
- 🛡 **Hata yönetimi** — geçersiz port, dolu port, bağlantı reddi, adres bulunamadı, zaman aşımı (5 sn), bağlantı kopması → kullanıcıya anlaşılır Türkçe mesaj
- 🔒 Gönderen adı sunucu tarafında belirlenir (istemci başkası adına mesaj atamaz)
- 🌐 Sunucu modunda yerel IP adresi gösterilir (aynı ağdaki diğer bilgisayarlar bağlanabilir)

## Mimari

| Sınıf | Görev |
|---|---|
| `Mesaj` | Mesaj modeli + satır tabanlı protokol (`TIP\|GÖNDEREN\|İÇERİK`) |
| `Sunucu` | `TcpListener` ile bağlantı kabulü, her istemci için async okuma döngüsü, yayın (broadcast) |
| `Istemci` | `TcpClient` ile bağlanma, async okuma döngüsü, gönderim |
| `SohbetPaneli` | GDI+ ile balon çizen, kaydırılabilir özel kontrol |
| `Form1` | Arayüz; olayları `BeginInvoke` ile UI thread'ine taşır |

## Kurulum ve Kullanım

```bash
git clone https://github.com/halithacbekkur/YMH219-ChatApp.git
cd YMH219-ChatApp
dotnet run
```

1. Uygulamayı açın → **Sunucu** sekmesi → port girin (varsayılan 5000) → **Sunucuyu Başlat**
2. Uygulamayı bir (veya birkaç) kez daha açın → **İstemci** → kullanıcı adı, sunucu IP'si (aynı bilgisayar için `127.0.0.1`) ve port → **Bağlan**
3. Mesaj yazıp **Enter** veya **Gönder**

## Ekran Görüntüleri

### İstemci — sohbet
![İstemci](screenshots/2-istemci-sohbet.png)

### Sunucu modu
![Sunucu](screenshots/3-sunucu.png)

### Bağlantı koptuğunda
![Koptu](screenshots/4-baglanti-koptu.png)

### Başlangıç
![Başlangıç](screenshots/1-baslangic.png)

## Testler

- **22 mantık testi** (gerçek TCP soketi üzerinden): protokol, bağlanma, yayın, aynı isim, ayrılma, dolu port, kapalı port, boş isim, sunucu kapanınca istemci bildirimi
- **13 arayüz testi**: 1 sunucu + 2 istemci formu aynı anda açılıp mesajlaştırıldı

## Bilinen Sınırlamalar

- Mesajlar şifrelenmez (düz metin TCP)
- Mesaj geçmişi kaydedilmez; uygulama kapanınca silinir
- Farklı bilgisayarlardan bağlanmak için Windows Güvenlik Duvarı'nda port izni gerekebilir
