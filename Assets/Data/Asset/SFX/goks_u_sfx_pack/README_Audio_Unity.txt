GOKS-U SFX Pack (20 file .WAV 44.1kHz 16-bit + AudioManager.cs)
===============================================================
1. Ekstrak folder ini ke Assets/Audio/SFX/ (pindahkan AudioManager.cs ke Assets/Scripts/Kitchen/Game/).
2. Buat GameObject kosong bernama "AudioManager" di scene awal, pasang skrip AudioManager.cs, lalu drag 20 file .wav ke slot masing-masing.
3. Khusus Kompor Wok (Semawar Jet Burner):
   - Saat mulai masak di WokCookingStation: panggil AudioManager.Instance?.StartWokCookingAudio();
     (otomatis memutar SFX_Wok_Ignite_Whoosh lalu lanjut loop SFX_Wok_Burner_Loop!)
   - Saat masakan matang / diangkat / gosong: panggil AudioManager.Instance?.StopWokCookingAudio();
   - Opsional di tengah masak: panggil AudioManager.Instance?.PlaySfx(AudioManager.Instance.wokFlareBurst);
