VOXEL RICE COOKER (LV 1, 2, 3) & MODULAR KITCHEN TABLE PACK
===========================================================

Skala seragam dengan VoxelHumanoid, Chiller, dan Kompor Wok (1 voxel = 0.04 m, pivot dasar-tengah 0,0,0):

1. Rice Cooker (3 Level):
   - RiceCooker_Lv1: Standar kecil (10x10x10 voxel -> 0.40 x 0.40 x 0.40 m)
   - RiceCooker_Lv2: Sedang digital (14x14x13 voxel -> 0.56 x 0.56 x 0.52 m)
   - RiceCooker_Lv3: Jumbo komersial hotel (18x18x17 voxel -> 0.72 x 0.72 x 0.68 m)

2. Meja Dapur Modular (Grid Tile 0.80 x 0.80 m, Tinggi Permukaan = 0.80 m):
   - Table_Modular_Straight: Meja lurus dengan backsplash belakang (geser tiap 0.80 m untuk menyambung!)
   - Table_Modular_Corner:   Meja sudut L dengan backsplash belakang & kanan
   - Table_Modular_Island:   Meja tengah/island rata tanpa backsplash (bisa disambung ke segala arah)

Cara Menaruh Item di Atas Meja di Unity:
- Semua meja memiliki tinggi permukaan tepat di Y = 0.80 m.
- Taruh RiceCooker_Lv1/2/3 (atau item dapur lain) sebagai child meja dengan Local Position (0, 0.80, 0) — langsung menapak pas!

Isi Folder:
- unity_dae/       -> Format COLLADA (.dae) siap drag ke Unity dengan material otomatis
- unity_obj/       -> Format OBJ (.obj) + rc_table_materials.mtl
- magicavoxel_vox/ -> Format MagicaVoxel (.vox) untuk diedit ulang
