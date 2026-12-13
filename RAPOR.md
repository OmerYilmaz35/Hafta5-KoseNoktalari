# Hafta 5 Ödevi — Köşe Noktaları Raporu

**Ders:** Dijital Oyunlarda Yapay Zekâ  
**Ödev:** Köşe Noktaları (`W0–W8` + `K1–K4`, Gidip Gelme Modu ve Yol Yumuşatma)

![Hafta 5 Köşe Noktaları Sahnesi](Screenshots/Hafta5_Sahne.png)

## 1. Eklenen Köşe Noktaları (Görünürlük Noktaları)
| Nesne | Konum `(x, y, z)` |
|---|---|
| `K1` | `(6, 0.5, 4)` |
| `K2` | `(14, 0.5, 4)` |
| `K3` | `(14, 0.5, 16)` |
| `K4` | `(6, 0.5, 16)` |

## 2. Ölçüm Tablosu (Unity 6 Gerçek Ölçüm — `TestBaslangic = (6.5, 0.5, 13.5)`, `TestHedef = (17.5, 0.5, 9.5)`)
| Graf | Düğüm | Kenar | Yol (düğümler) | A* genişletilen | Dijkstra genişletilen | Uzunluk (m) |
|---|---|---|---|---|---|---|
| Halka (`K1–K4` kapalı) | 9 | 9 | `W8 → W7 → W0 → W1 → W2 → W3` | 8 | 9 | 38,9 |
| **Halka + köşeler (`K1–K4` açık)** | **13** | **23** | **`K4 → K3 → W3`** | **4** | **10** | **18,5** |

## 3. Görev 4 — Üç Cümlelik Yorum
1. **Yol neden kısaldı?** 4.2'deki görünürlük noktaları (points of visibility) ilkesine göre en kısa yol engellerin dış köşelerini sıyırarak geçer; `K1–K4` düğümleri U engelinin dış köşelerinin 1 m dışına yerleştirildiği için NPC uzak dış halkaya sapmadan doğrudan `K4 → K3 → W3` üzerinden geçerek yolu `38,9 m`'den **`18,5 m`**'ye (yaklaşık %52,4 daha kısa) düşürdü.
2. **Genişletilen düğüm sayısı arttı mı, azaldı mı? Neden?** Toplam düğüm sayısı `9`'dan `13`'e ve kenar sayısı `9`'dan `23`'e çıkmasına rağmen, `K4` başlangıca doğrudan görünür ve hedef yönünde olduğu için A*'ın genişlettiği düğüm sayısı `8`'den **`4`**'e düştü; buna karşılık sezgiselsiz çalışan Dijkstra daha fazla düğüm (`9 → 10`) genişletti (kaba–ince graf ödünleşimi).
3. **Izgaradaki 19 m'lik yolla karşılaştırıldığında ne söylüyor?** 400 hücrelik ızgarada A* `71` düğüm genişleterek `19 m`'lik basamaklı bir yol bulurken, yalnızca `13` düğümlü köşe-destekli waypoint grafı sadece `4` düğüm genişleterek daha bile kısa (`18,5 m`) bir rota üretti; bu da iyi yerleştirilmiş az sayıda görünürlük noktasının hem arama hızı hem yol kalitesi açısından üstünlüğünü gösterir.

## 4. Görev 3 (Ping-Pong) ve Ek Görev (+10: Yol Yumuşatma)
- `NpcWaypointGuard.cs` içinde `pingPong = true` iken devriye sırası `0 1 2 1 0 1 2...` şeklinde gidip gelir; `pingPong = false` iken döngü modu bozulmadan çalışır.
- `smoothPath = true` iken `PlanTo()` sonunda `SmoothCurrentPath()` çağrılır ve `graph.CanSee` ile görülebilen en uzak noktaya doğrudan atlanarak ara noktalar silinir.
