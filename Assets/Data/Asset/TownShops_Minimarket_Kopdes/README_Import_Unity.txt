GOKS-U — 3D Voxel Pack: Minimarket & Kopdes Merah Putih (Exterior + Interior)
=============================================================================

Isi Paket:
1. Minimarket_Exterior_12m.obj              (12.0m x 4.8m x 6.5m)
2. Minimarket_Interior_Room_14x10m.obj      (14.0m x 3.8m x 10.0m, cutaway -X / -Z)
3. KopdesMerahPutih_Exterior_14m.obj        (14.0m x 4.5m x 6.5m)
4. KopdesMerahPutih_Interior_Room_16x11m.obj(16.0m x 4.0m x 11.0m, cutaway -X / -Z)
5. TownShops_Atlas.png                      (1024x1024 shared pastel voxel texture)
6. TownShops_Atlas.mtl                      (shared material reference)

Cara Import di Unity 6 (URP):
1. Ekstrak folder ini ke: Assets/Data/Asset/TownShops_Minimarket_Kopdes/
2. Klik TownShops_Atlas.png di Inspector:
   - Filter Mode : Point (no filter)
   - Compression : None
   - Klik Apply
3. Buat Material URP (Universal Render Pipeline/Lit) bernama Mat_TownShops:
   - Base Map   : TownShops_Atlas.png
   - Smoothness : 0.12 (matte pastel voxel)
4. Pada setiap file .obj (tab Materials), assign Mat_TownShops lalu klik Apply.
5. Semua model sudah memakai skala real-life (1 unit = 1 meter, Bottom-Center pivot Y=0)
   dan interior sudah terbuka di sisi -X dan -Z agar cocok dengan kamera isometrik (-X, +Y, -Z).
