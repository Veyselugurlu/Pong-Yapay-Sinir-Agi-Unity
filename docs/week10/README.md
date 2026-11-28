# Rapor 9 (Hafta 10): Pin-Pon Oynayan Yapay Sinir Ağı

BLM5026 Bilgisayar Oyunlarında Yapay Zeka · Veysel Uğurlu · Unity 6.3 LTS (6000.3.25f1) · Universal 2D · Input System 1.20

![Pong oynayan sinir ağı](images/pong_ann.gif)

*Sağdaki beyaz raketi bir yapay sinir ağı yönetiyor. Ağ her karede topun nereye gideceğine bakarak kendini güncelliyor ve birkaç saniye içinde topu karşılamaya başlıyor.*

---

## 1. Özet

Bir Pong oyununda raket, 6 girişli ve 1 çıkışlı küçük bir yapay sinir ağıyla hareket ettirildi. Ağa topun konumu, topun hızı ve raketin konumu veriliyor; ağ da raketin yukarı ya da aşağı ne hızla gideceğini söylüyor. Eğitim için gereken "doğru cevap", topun hızı yönünde atılan bir ışınla (raycast) bulunuyor: ışının arka duvara çarptığı nokta ile raket arasındaki fark ağa hedef olarak veriliyor.

| Durum (10 seed, 10 dakika) | İlk 1 dakika | Son 5 dakika |
|---|---|---|
| Raket hareketsiz (kontrol) | %25.5 | %24.0 |
| Öğrenme hızı 0.001 | %44.5 | %41.9 |
| Öğrenme hızı 0.11 | %93.9 | %93.9 |
| 0.11 + sekme ışını | %99.0 | %94.8 |
| 0.11, 5. dakikada ağırlıklar donduruldu | %93.9 | %16.4 |

Öğrenme hızı 0.11 ile raket ilk dakikada topların %94'ünü kurtardı. Kenarlardan sekmeyi de hesaba katan iyileştirme bunu %99'a çıkardı. Ağırlıklar dondurulduğunda ise başarı hareketsiz raketin bile altına düştü: ağ, topun gideceği yeri genel bir kural olarak öğrenmedi; her karede o anki hedefe göre güncellenerek onu izledi.

## 2. Temel kavramlar

| Kavram | Bu projedeki karşılığı |
|---|---|
| Yapay sinir ağı (ANN) | Girişleri ağırlıklarla çarpıp toplayan ve sonucu bir fonksiyondan geçiren nöron katmanları |
| Giriş | Topun x ve y konumu, topun x ve y hızı, raketin x ve y konumu (6 sayı) |
| Çıkış | Raketin y yönündeki hızı, -1 ile 1 arası (1 sayı) |
| Gizli katman | 4 nörondan oluşan tek bir ara katman |
| tanh | -1 ile 1 arasında değer veren aktivasyon fonksiyonu |
| Öğrenme hızı | Ağın bir hatadan sonra ağırlıklarını ne kadar değiştireceği |
| Raycast (ışın) | Bir noktadan belirli bir yöne gönderilen hayali çizgi; ilk çarptığı nesneyi bildirir |
| Katman maskesi | Işının yalnızca belirli katmandaki nesneleri görmesini sağlar; burada 9. katman (backwall) |

## 3. Kurulum

- Unity 6.3'te yeni bir 2D projesi (Universal 2D) oluşturuldu ve PongStarter2022 paketi içe aktarıldı.
- `tops`, `backwall` ve `ball` etiketleri ile 8 (ball) ve 9 (backwall) numaralı katmanlar eklendi. Üst ve alt kenarlar `tops`, kırmızı duvar `backwall` etiketli; üçü de 9. katmanda.
- Topun CircleCollider2D malzemesi `Bounce` (sürtünme 0, esneklik 1).
- MoveBall topa eklendi, Blip ve Blop ses kaynakları atandı. Brain adlı boş nesneye Brain scripti eklendi, Paddle ve Ball atandı.

Bu adımları her seferinde aynı şekilde yapan bir editor scripti yazıldı: Unity menüsünde **Pong ANN → 1. Sahneyi Kur**.

Unity 6.3 için iki düzeltme gerekti. `Rigidbody2D.velocity` yerine `linearVelocity` kullanıldı. Topu yeniden başlatan boşluk tuşu eski `Input.GetKeyDown` yerine Input System ile okundu, çünkü projede eski giriş sistemi kapalı. Ayrıca Brain dosyası sınıf adıyla aynı olacak şekilde `Brain.cs` olarak kaydedildi; Unity, dosya adı ile sınıf adı farklı olan bir script'i bileşen olarak ekleyemiyor.

| | |
|---|---|
| ![Brain ayarları](images/editor/01_scene_brain_inspector.png) | ![Top](images/editor/02_ball_moveball.png) |
| *Pong sahnesi ve Brain'in ayarları* | *Top: ball etiketi ve katmanı, Bounce malzemesi, Blip ve Blop* |
| ![Arka duvar](images/editor/03_backwall_tag_layer.png) | ![Oyun](images/editor/04_play_lr011.png) |
| *Kırmızı duvar: backwall etiketi ve katmanı* | *Öğrenme hızı 0.11 ile oyun* |

## 4. Brain nasıl çalışıyor?

```csharp
ann = new ANN(6, 1, 1, 4, learningRate);   // 6 giriş, 1 çıkış, 1 gizli katman, 4 nöron
```

Her karede şu adımlar uygulanıyor:

1. Raket, bir önceki karede hesaplanan hızla hareket ettiriliyor: `y + yvel × Δt × 15`, sonra 8.8 ile 17.4 arasına sınırlanıyor.
2. Toptan, hızının yönüne doğru bir ışın gönderiliyor. Işın yalnızca 9. katmanı (kenarlar ve arka duvar) görüyor.
3. Işın arka duvara çarparsa çarpma noktasının y değeri ile raketin y değeri arasındaki fark (`dy`) hesaplanıyor.
4. Ağa 6 giriş ve hedef olarak `dy` veriliyor; ağ bir çıkış üretiyor ve ağırlıklarını günceliyor.
5. Çıkış, bir sonraki karede raketin hızı olarak kullanılıyor. Işın arka duvara çarpmazsa raket duruyor.

```csharp
RaycastHit2D hit = Physics2D.Raycast(ball.transform.position, brb.linearVelocity, 1000, 1 << 9);
if (hit.collider != null && hit.collider.CompareTag("backwall"))
{
    float dy = hit.point.y - paddle.transform.position.y;
    yvel = (float)Run(bx, by, bvx, bvy, px, py, dy, true)[0];
}
```

### Sekme ışını (iyileştirme)

Top önce üst ya da alt kenara gidiyorsa ilk ışın arka duvara değil kenara çarpar ve ağ o karede hedef alamaz. İyileştirmede ışın kenara çarptığında aynı noktadan yansıyan yönde ikinci bir ışın gönderildi; bu ikinci ışın arka duvara çarparsa o nokta hedef olarak kullanıldı.

```csharp
Vector2 reflected = Vector2.Reflect(brb.linearVelocity, hit.normal);
RaycastHit2D bounce = Physics2D.Raycast(hit.point + hit.normal * 0.01f, reflected, 1000, 1 << 9);
```

## 5. Deney düzeni

Oyunda top hiç sıfırlanmıyor ve Bounce malzemesi sürtünmesiz, tamamen esnek olduğu için top hiç yavaşlamıyor. İlk denemelerde bu yüzden top birkaç saniye sonra hep aynı yolu tekrarlamaya başladı; hareketsiz bir raket bile yol rakete denk geldiğinde topların tamamını, denk gelmediğinde hiçbirini "kurtardı". Ölçüm raketi değil topun düştüğü yolu gösteriyordu.

Bu nedenle deneylerde her sayı bir servis olarak oynandı: top rakete ya da arka duvara değdiğinde başlangıç noktasından rastgele bir yöne yeniden atıldı. 8 saniye boyunca ikisine de değmezse takıldı sayılıp yeniden atıldı. Ağ bütün servisler boyunca öğrenmeye devam etti. Ayrıca:

- Her koşul 10 farklı seed ile ve 600 oyun saniyesi (yaklaşık 500 servis) boyunca oynandı.
- Oyun her karede sabit 1/60 saniye ilerletildi; aynı seed ile yapılan iki koşunun sonuçları birebir aynı çıktı.
- Kurtarma oranı = rakete değen top / (rakete değen + arka duvara değen top).
- Koşular Unity build'i ile grafik olmadan çalıştırıldı ([PongExperiment.cs](../../Assets/Pong/Scripts/PongExperiment.cs), [run_experiments.py](../../tools/run_experiments.py)).

## 6. Sonuçlar

![Öğrenme eğrileri](images/learning_curves.png)

![Karşılaştırma](images/comparison.png)

| Koşul | İlk 1 dakika | Son 5 dakika | Son 5 dakikada en düşük / en yüksek seed |
|---|---|---|---|
| Raket hareketsiz | 25.5 ± 11.3 | 24.0 ± 1.5 | 21.8 / 25.8 |
| Öğrenme hızı 0.001 | 44.5 ± 6.5 | 41.9 ± 2.4 | 38.6 / 45.7 |
| 0.001 + sekme ışını | 48.5 ± 7.0 | 48.8 ± 6.8 | 42.5 / 66.0 |
| Öğrenme hızı 0.11 | 93.9 ± 3.5 | 93.9 ± 1.6 | 90.4 / 96.0 |
| 0.11 + sekme ışını | 99.0 ± 1.7 | 94.8 ± 9.0 | 69.2 / 98.8 |
| 0.11 + tanh türevi | 93.9 ± 3.6 | 94.3 ± 1.2 | 92.0 / 96.0 |

*Kurtarma oranı (%), 10 seed'in ortalaması ± standart sapması.*

### 6.1 Öğrenme hızı: 0.11 ve 0.001

0.11 ile raket ilk 30 saniyede topların %93'ünü kurtardı ve bu oran 10 dakika boyunca korundu. 0.001 ile oran %40 ile %45 arasında kaldı; hareketsiz raketin (%24) üstünde ama topu düzenli karşılayamadı. Bu ağ yapısında ve 10 dakikalık sürede düşük öğrenme hızı ağın hedefe yetişmesini engelledi.

### 6.2 Sekme ışını

Sekme ışını, ağın hedef bulduğu kare sayısını servis başına 63.9'dan 70.4'e çıkardı (%10 daha fazla eğitim örneği). Öğrenme hızı 0.11 ile ilk dakikadaki başarı %93.9'dan %99.0'a, 0.001 ile son 5 dakikadaki başarı %41.9'dan %48.8'e çıktı.

Bir seed'de (8) ağ 8. dakikadan sonra bozuldu ve başarı %90'lardan %12 ile %25 arasına düştü. Son 5 dakikanın büyük standart sapması (± 9.0) bu tek koşudan geliyor; yüksek öğrenme hızında ağırlıkların bir anda kararsız hale gelebildiğini gösteriyor.

![Eğitim örnekleri](images/training_samples.png)

![Sekme ışını açık](images/editor/05_play_bounce.png)

### 6.3 Ağ öğrendi mi, yoksa hedefi mi izliyor?

Ağ her karede hedefe göre güncellendiği için iyi sonucun nereden geldiği ayrıca sınandı: ağ 5 dakika eğitildi, sonra ağırlıkları donduruldu. Donmuş ağ yalnızca tahmin yaptı, hedef (`dy`) kullanılmadı.

![Dondurma deneyi](images/freeze_test.png)

| Koşul | İlk 5 dakika (öğrenme açık) | Son 5 dakika (ağırlıklar donuk) |
|---|---|---|
| 0.11 | %93.9 (ilk dakika) | %16.4 ± 3.6 |
| 0.11 + sekme ışını | %99.0 (ilk dakika) | %17.8 ± 4.1 |
| 0.001 | %44.5 (ilk dakika) | %15.1 ± 3.4 |
| Kıyas: hareketsiz raket | | %24.0 |

Ağırlıklar dondurulunca başarı her üç koşulda da hareketsiz raketin altına indi. Bu, ağın top konumundan raket hızına giden genel bir eşleme öğrenmediğini gösteriyor. Hedef `dy` dünya biriminde ve raket 8.8 ile 17.4 arasında hareket ettiği için birkaç birime kadar çıkabiliyor; tanh çıkışı ise -1 ile 1 arasında kalıyor. Bu yüzden her güncelleme çıkışı o anki `dy`'nin işaretine doğru hızla itiyor. Yüksek öğrenme hızıyla bu, raketi hedefe doğru süren bir geri besleme döngüsü gibi çalışıyor. Güncelleme durunca son ağırlıklar yalnızca son durumlara uygun kalıyor; donmuş raketin hareketsiz raketten de kötü olması, raketi büyük olasılıkla yanlış bir yöne sürüklemesinden kaynaklanıyor.

### 6.4 Ek deney: tanh türevi

Ağın kodunda aktivasyon tanh olduğu halde geri yayılımda sigmoid'in türevi (`o·(1−o)`) kullanılıyor; tanh'ın türevi `1−o²`. Türev düzeltildiğinde sonuç pek değişmedi (son 5 dakika %93.9 yerine %94.3). Kodda çıkış katmanının ağırlıkları türevsiz olarak doğrudan hatayla güncellendiği için türev yalnızca gizli katmanı ve bias değerlerini etkiliyor; raketi asıl çıkış katmanı yönettiği için fark küçük kaldı.

## 7. Bu deneyden çıkarılamayacak sonuçlar

- Ağın Pong oynamayı genel olarak öğrendiği söylenemez; dondurma deneyi aksini gösteriyor.
- Sonuçlar bu düzene bağlıdır: servis düzeni, 10 dakikalık süre, 6-4-1 ağ ve tanh. Daha uzun eğitim ya da farklı girişler başka sonuç verebilir.
- 0.001'in hiç işe yaramadığı söylenemez; yalnızca 10 dakikada 0.11 kadar iyi sonuç vermedi.

## 8. Çalıştırma

1. Unity Hub → Add project from disk → depo klasörü (Unity 6000.3.x).
2. `Assets/Pong/Scenes/Pong.unity` → **Play**. Boşluk tuşu topu yeniden atar.
3. Brain nesnesinde **Learning Rate** ve **Use Bounce Raycast** değiştirilebilir.
4. Deneyler: **Pong ANN → 2. Windows Build Al**, ardından `python tools/run_experiments.py` ve `python tools/plot_experiments.py`.

## 9. Kaynaklar

- Ders sunusu ve PongStarter2022 paketi: *Bilgisayar Oyunlarında Yapay Zeka, Hafta 6: Pin-Pon Oynayan Yapay Sinir Ağı*, BLM5026, 2026.
- D. E. Rumelhart, G. E. Hinton, R. J. Williams, "Learning representations by back-propagating errors," *Nature*, 323, 533-536, 1986.
- I. Goodfellow, Y. Bengio, A. Courville, *Deep Learning*, MIT Press, 2016.
- Unity Documentation: Physics2D.Raycast, Rigidbody2D.linearVelocity, Input System.
