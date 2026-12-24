NPC_PakBudi — 3D Voxel Pack untuk GOKS-U (100% Match Art Style NPC_Customers_OBJ)
=================================================================================

Folder target di Unity: Assets/Data/Asset/Char/NPC_PakBudi/

Hierarchy & Local Position di Unity (cocok langsung dengan NPC anim.controller):
NPC_PakBudi  (Pasang Animator -> NPC anim.controller di sini)
 └── Torso          (Local Position:  0.00,  0.72, 0.00)
      ├── Head          (Local Position:  0.00,  0.60, 0.00)
      ├── Arm_L         (Local Position: -0.20,  0.52, 0.00)
      ├── Arm_R         (Local Position:  0.20,  0.52, 0.00)
      ├── Leg_L_Upper   (Local Position: -0.08,  0.00, 0.00)
      │    └── Leg_L_Lower (Local Position: 0.00, -0.36, 0.00)
      └── Leg_R_Upper   (Local Position:  0.08,  0.00, 0.00)
           └── Leg_R_Lower (Local Position: 0.00, -0.36, 0.00)

Pengaturan Import Texture di Unity:
- Klik NPC_PakBudi_Palette.png -> Filter Mode: Point (no filter), Compression: None.
- Material PakBudiMat -> URP/Lit atau URP/Simple Lit, Smoothness: 0.10.
- Jangan pasang NpcSkinRandomizer di Pak Budi agar batik & pecinya tidak tertimpa.
