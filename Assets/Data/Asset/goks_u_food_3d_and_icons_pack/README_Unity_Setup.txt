GOKS-U — 3D Voxel Food & UI Icon Pack (54 .obj Models + 26 .png Icons)
=====================================================================
1. Copy seluruh folder ini ke dalam Assets/Data/Asset/Food_Pack_Complete/ di Unity.
2. Pilih Food_Voxel_Atlas.png -> Inspector:
   - Filter Mode: Point (no filter)
   - Compression: None
   - Klik Apply.
3. Untuk semua file di folder Icons/:
   - Pilih semua PNG -> Texture Type: Sprite (2D and UI) -> Apply.
4. Pasang ke ScriptableObject:
   - IngredientDefinition -> Item Prefab: 3D_Models/Ingredients/Ing_*.obj
   - RecipeDefinition:
       * Raw Dish Prefab    : 3D_Models/RawDishes/RawDish_*.obj
       * Wok Dish Prefab    : 3D_Models/WokDishes/WokDish_*.obj (tanpa piring)
       * Cooked Dish Prefab : 3D_Models/CookedDishes/CookedDish_*.obj (dengan piring)
       * Burned Dish Prefab : 3D_Models/BurnedDishes/BurnedDish_OnPlate.obj
                              (dan BurnedDish_Wok.obj untuk visual gosong di atas wok)
5. Spesifikasi Teknis:
   - Skala voxel 0.022m (sesuai Voxel_Food_Set_6 & Wok_Pan.obj)
   - Pivot Bottom-Center (0, 0, 0), 1 Shared Material, 0 Z-fighting overlaps.
