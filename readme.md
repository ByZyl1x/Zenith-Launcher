<div align="center">

<!-- Logonu GitHub'a yükledikten sonra aşağıdaki satırın başındaki ve sonundaki yorum işaretlerini kaldırıp dosya yolunu kontrol edebilirsin -->
<!-- <img src="Assets/logo.png" alt="Zenith Launcher Logo" width="140" /> -->

# ⚡ Zenith Launcher (ZLauncher)

**Modern, hızlı ve özelleştirilebilir açık kaynaklı Minecraft launcher.**  
C# (.NET 10) ve Avalonia UI ile geliştirilmiştir.

![Platform](https://img.shields.io/badge/Platform-Windows-0078D6?style=for-the-badge&logo=windows&logoColor=white)
![Framework](https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![UI](https://img.shields.io/badge/UI-Avalonia-8B44AC?style=for-the-badge)
![License](https://img.shields.io/badge/License-MIT-green?style=for-the-badge)

[İndir (Releases)](https://github.com/KULLANICI_ADIN/Zenith-Launcher/releases) • [Özellikler](#-özellikler) • [Kurulum](#-kurulum-ve-çalıştırma) • [Derleme](#-kaynak-kodundan-derleme)

</div>

---

## ✨ Özellikler

- **🗂️ İzole Profil Sistemi (Instances):** Her profil kendi `instances/<profil>/` klasöründe ayrı dünyalar, modlar ve ayarlarla çalışır; `versions`, `libraries` ve `assets` klasörleri ise ortak kullanılarak disk alanından tasarruf edilir.
- **📦 Modrinth API Entegrasyonu:** Launcher içinden doğrudan sürüm uyumlu mod arama, ikon önizleme, tek tıkla indirme ve yüklü modları açıp kapatma (`.jar` / `.jar.disabled`).
- **🧵 Tek Tıkla Fabric Kurulumu:** Seçili Minecraft sürümü için en güncel Fabric Loader profilini otomatik indirip kurar.
- **🚀 Aikar's G1GC Performans Optimizasyonu:** Ayarlardan açılıp kapatılabilen hazır JVM bellek ve çöp toplama (GC) bayrakları ile daha akıcı oyun deneyimi.
- **🔐 Microsoft & Çevrimdışı Giriş Desteği:** Orijinal Microsoft hesabıyla (OAuth) veya çevrimdışı kullanıcı adıyla giriş yapabilme; oturumlar yerel olarak hatırlanır.
- **🌐 Çift Dil Desteği (TR / EN):** Arayüz üzerinden anında Türkçe ve İngilizce geçişi.
- **📡 Canlı Sunucu Durumu & Konsol Logları:** Sunucu aktiflik/oyuncu sayısı/ping takibi ve oyun içi canlı çıktı konsolu.

---

## 📥 Kurulum ve Çalıştırma

1. [**Releases**](https://github.com/KULLANICI_ADIN/Zenith-Launcher/releases) sayfasına gidin.
2. En güncel sürümden **`MinecraftLauncher.exe`** dosyasını indirin.
3. Ek bir kurulum veya .NET SDK gerekmeden doğrudan çalıştırın.

---

## 🛠️ Kaynak Kodundan Derleme

Projeyi kendiniz derlemek isterseniz bilgisayarınızda **.NET 10 SDK** kurulu olmalıdır:

```powershell
# Depoyu klonlayın
git clone [https://github.com/KULLANICI_ADIN/Zenith-Launcher.git](https://github.com/KULLANICI_ADIN/Zenith-Launcher.git)
cd Zenith-Launcher

# Geliştirme modunda çalıştırın
dotnet run

# Tek dosya Windows (.exe) çıktısı alın
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -p:DebugSymbols=false