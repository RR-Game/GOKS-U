WARUNG KLASIK 10x10 VOXEL ROOM — SIAP PAKAI UNTUK KITCHENGRIDMANAGER
====================================================================

Ukuran & Sinkronisasi Grid (100% cocok dengan KitchenGridManager.cs):
- Lantai dalam : 8.00 x 8.00 m (10 x 10 tile, masing-masing 0.80 x 0.80 m)
- Permukaan lantai tepat di Y = 0.00 m
- Ketebalan tembok (+Z dan +X) berada DI LUAR area 8x8 m (4.00 s/d 4.28 m)
  sehingga seluruh 100 tile grid bisa dipakai penuh tanpa terpotong tembok!
- Tinggi tembok: 3.20 m (keramik putih 0..1.40 m, cat hijau toska 1.40..3.20 m, roster beton 2.36..2.80 m)
- Bersih tanpa pintu, jendela, kipas angin, dan papan menu — bebas dipasang properti sendiri.

Setting di Unity Inspector:
1. Taruh Warung_Room_10x10.dae (atau .obj) di Position (0, 0, 0), Rotation (0, 0, 0), Scale (1, 1, 1).
2. Di KitchenGridManager:
   - tileSize        = 0.80
   - gridWidth       = 10
   - gridHeight      = 10
   - gridOriginWorld = (-4, 0, -4)
