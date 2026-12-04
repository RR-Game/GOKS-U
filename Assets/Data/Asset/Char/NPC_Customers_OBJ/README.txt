PAKET 3 SKIN NPC (OBJ ONLY + TEXTURE PNG) — LUTUT BISA DITEKUK UNTUK DUDUK DI KURSI
===================================================================================

Hierarchy & Posisi Lokal di Unity (untuk masing-masing skin NPC_Karyawan, NPC_Ojol, NPC_MbaKasual):
NPC_Root  (Pasang Animator di sini)
 └── Torso          (Local Position:  0.00,  0.72, 0.00)
      ├── Head          (Local Position:  0.00,  0.60, 0.00)
      ├── Arm_L         (Local Position: -0.20,  0.52, 0.00)
      ├── Arm_R         (Local Position:  0.20,  0.52, 0.00)
      ├── Leg_L_Upper   (Local Position: -0.08,  0.00, 0.00)  [Anchor: pinggul]
      │    └── Leg_L_Lower (Local Position: 0.00, -0.36, 0.00) [Anchor: lutut]
      └── Leg_R_Upper   (Local Position:  0.08,  0.00, 0.00)  [Anchor: pinggul]
           └── Leg_R_Lower (Local Position: 0.00, -0.36, 0.00) [Anchor: lutut]

Pengaturan Texture:
- Klik NPC_Palette.png di Unity -> Filter Mode: Point (no filter), Compression: None.

Animasi (animations/):
- NPC_Idle.anim, NPC_Walk.anim, NPC_Carry_Idle.anim, NPC_Carry_Walk.anim, NPC_Sit_Eat.anim (lutut ditekuk 90° pas di kursi tinggi 0.44 m!).
