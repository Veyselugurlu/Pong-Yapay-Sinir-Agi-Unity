# Pin-Pon Oynayan Yapay Sinir Ağı (Unity 6.3)

BLM5026 Bilgisayar Oyunlarında Yapay Zeka · Rapor 9 (Hafta 10) · Veysel Uğurlu
Bursa Teknik Üniversitesi, Bilgisayar Mühendisliği Yüksek Lisans · Doç. Dr. İzzet Fatih Şentürk

![Pong oynayan sinir ağı](docs/week10/images/pong_ann.gif)

Pong oyunundaki raket, 6 girişli (top konumu, top hızı, raket konumu) ve 1 çıkışlı (raket hızı) bir yapay sinir ağıyla yönetiliyor. Ağ, topun hızı yönünde gönderilen bir ışının arka duvara çarptığı noktayı hedef alarak her karede güncelleniyor.

| Durum (10 seed, 10 dakika) | Kurtarma oranı, son 5 dakika |
|---|---|
| Raket hareketsiz | %24.0 |
| Öğrenme hızı 0.001 | %41.9 |
| Öğrenme hızı 0.11 | %93.9 |
| 0.11 + sekme ışını | %94.8 (ilk dakikada %99.0) |
| 0.11, ağırlıklar 5. dakikada donduruldu | %16.4 |

Ayrıntılı açıklama, kod ve bütün deneyler: [docs/week10/README.md](docs/week10/README.md)

## Çalıştırma

1. Unity Hub → Add project from disk → bu klasör (Unity 6000.3.x).
2. `Assets/Pong/Scenes/Pong.unity` → **Play**. Boşluk tuşu topu yeniden atar.
3. Brain nesnesinde öğrenme hızı ve sekme ışını değiştirilebilir.

## Proje yapısı

```
Assets/Pong/Scripts/ANN/   Neuron, Layer, ANN
Assets/Pong/Scripts/       Brain, MoveBall, PongExperiment
Assets/Pong/Editor/        sahne kurucu ve rapor görüntüleri (menü: Pong ANN)
Assets/Pong/Scenes/        Pong.unity
docs/week10/               rapor sayfası, grafikler, deney verisi
tools/                     deney, grafik ve animasyon scriptleri (Python)
```

Her hafta ayrı bir `feature/...` dalında geliştirilir ve Pull Request ile `main` dalına birleştirilir.
