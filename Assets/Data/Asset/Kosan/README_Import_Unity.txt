GOKS-U — Interior Kosan Standar Indonesia (9 Model .OBJ Terpisah)
=================================================================
Cara Import di Unity 6 (URP):
1. Ekstrak seluruh isi folder ini ke Assets/Data/Asset/Kosan/
2. Klik Kosan_Atlas.png -> Inspector:
   - Filter Mode: Point (no filter)
   - Compression: None
   - Generate Mip Maps: OFF
   Lalu Apply.
3. Buat 1 Material URP/Lit (atau Simple Lit) bernama Mat_Kosan, masukkan Kosan_Atlas.png ke Base Map, lalu assign ke semua 9 model .obj.
4. Semua model menggunakan pivot Bottom-Center (0,0,0) dan skala 1 unit = 1 meter (cocok dengan karakter 1,76 m).

Rekomendasi Koordinat Susunan Default (Relatif terhadap Kosan_Room_Shell di 0,0,0):
- Kosan_Pintu.obj         : Pos ( 1.90, 0.10, -1.10) | Rot Y =  90
- Kosan_Kasur.obj         : Pos (-1.25, 0.10,  0.80) | Rot Y =   0
- Kosan_LemariPlastik.obj : Pos ( 1.45, 0.10,  1.25) | Rot Y =  90
- Kosan_KulkasKecil.obj   : Pos ( 1.45, 0.10,  0.15) | Rot Y =  90
- Kosan_MejaBelajar.obj   : Pos ( 0.15, 0.10,  1.45) | Rot Y =   0
- Kosan_KursiPlastik.obj  : Pos ( 0.15, 0.10,  0.75) | Rot Y = 180
- Kosan_RakSepatu.obj     : Pos ( 1.25, 0.10, -1.65) | Rot Y = 180
- Kosan_TongSampah.obj    : Pos (-0.55, 0.10,  1.50) | Rot Y =   0
