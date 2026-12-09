MODULAR VOXEL ROAD PACK (OBJ + SHARED TEXTURE ATLAS)
====================================================
Cocok untuk Unity 6 (URP, Android) - Gaya Voxel Pastel Diorama

ISI PAKET:
- 12 file .obj modular (semua pivot di Bottom-Center 0,0,0)
- Road_Atlas.png (1024x1024, 4x4 grid, 16 tile warna/pola voxel)
- Road_Modular_Pack.mtl (material tunggal mengarah ke Road_Atlas.png)

UKURAN GRID & SNAPPING DI UNITY:
- Semua modul utama berukuran 5.0m x 5.0m (tinggi aspal 0.04m, trotoar 0.15m, kanstin 0.16m).
- Modul setengah panjang (Road_02_Straight_Half_2_5m) berukuran 5.0m x 2.5m.
- Modul trotoar ekstra (Road_08_Sidewalk_Tile_2_5m) berukuran 2.5m x 2.5m.
- Aktifkan Grid Snapping di Unity (Move Increment = 2.5 atau 5.0, Rotate = 90 derajat) agar semua jalan menyambung presisi tanpa celah!

CARA SETUP 1 MATERIAL (OPTIMAL ANDROID / SRP BATCHER):
1. Extract semua file ke satu folder di Unity, misal: Assets/Art/Roads/
2. Klik Road_Atlas.png -> Inspector:
   - Filter Mode: Point (no filter) untuk tampilan voxel tajam, atau Bilinear jika ingin sedikit halus.
   - Compression: ASTC / Normal Quality (Android).
   - Klik Apply.
3. Buat 1 Material baru (URP/Lit atau URP/Simple Lit), namai: Mat_Road_Atlas.
   - Masukkan Road_Atlas.png ke Base Map.
   - Smoothness: 0.15 (agar aspal & trotoar tidak terlalu mengilap).
4. Pilih semua file .obj -> tab Materials -> Location: Use External Materials / atau langsung drag Mat_Road_Atlas ke slot RoadAtlasMat.
5. Centang "Static" (Batching Static) pada semua potongan jalan di Scene agar draw call Android super ringan!
