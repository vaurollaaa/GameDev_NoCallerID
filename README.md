# No Caller ID

Game horror-thriller first-person bertema kesadaran penipuan (scam awareness), dibuat dengan Unity 6 untuk UTS Game Development.

> Angkat setiap telepon. Jangan percaya apa pun yang belum kamu verifikasi.

Kamu petugas jaga malam di Kios Arunika. Telepon terus berdering. Sebagian dari nasabah sungguhan, sebagian dari penipu yang meminta kata sandi, OTP, atau kode verifikasi. Yang bikin seram bukan monster, tapi manipulasinya: setiap pilihan yang salah membuat lampu meredup, pintu terbuka, dan sosok di luar kios makin mendekat.

![Kios Arunika](Docs/screenshots/kios.png)

## Cara main

1. Masuk ke kios, lalu duduk di kursi (`E`).
2. Saat telepon berdering, angkat dengan `E`.
3. Dengarkan penelepon, lalu pilih:
   - **Berikan**: turuti permintaannya. Cepat, tapi berbahaya kalau penelepon itu penipu.
   - **Verifikasi**: telepon balik nomor resmi Arunika atau cek data nasabah. Lebih lambat, tapi aman.
   - **Tutup**: akhiri panggilan. Tepat untuk penipu, salah untuk nasabah yang butuh bantuan.
4. Selama penelepon bicara, klik kata yang mencurigakan (misalnya "kode OTP" atau "5 menit lagi"). Setiap tanda bahaya yang ketemu bernilai +3 poin, salah klik -1 poin.
5. Kamu punya 3 perisai. Setiap pilihan salah mengambil satu perisai. Bertahan sampai pagi untuk menang.

| Tombol | Aksi |
|---|---|
| `W` `A` `S` `D` | Berjalan |
| `Shift` | Lari |
| `Space` | Lompat |
| Mouse | Melihat sekeliling |
| `E` | Buka pintu / duduk / angkat telepon |
| `F` | Saklar lampu |
| `Esc` | Menu jeda |

## Fitur

**Verifikasi yang terasa nyata.** Memilih Verifikasi memutar panggilan singkat ke nomor resmi Arunika atau pengecekan data nasabah, lalu menunjukkan kebenarannya. Jalur yang benar memang lebih lambat, sama seperti di dunia nyata.

![Verifikasi ke nomor resmi](Docs/screenshots/verifikasi.png)

**Dread meter tanpa angka.** Pilihan salah memicu vignette merah, guncangan kamera, dan detak jantung. Pilihan benar memberi napas lega. Ruangan ikut berubah sesuai sisa perisai: lampu berkedip dan meredup, pintu terbuka sedikit, dan siluet muncul di ambang pintu.

![Pilihan salah](Docs/screenshots/pilihan-salah.png)
![Siluet di pintu](Docs/screenshots/siluet.png)

**Debrief di akhir malam.** Layar hasil mencatat setiap telepon, apakah kamu benar atau salah, dan tanda bahaya (red flag) yang bisa dibawa pulang ke dunia nyata.

![Debrief](Docs/screenshots/debrief.png)

**Menu jeda.** Tekan `Esc` untuk menjeda permainan dan mengatur volume. Pengaturan volume tersimpan untuk sesi berikutnya.

![Menu jeda](Docs/screenshots/jeda.png)

## Pola penipuan yang diajarkan

| Telepon | Pola | Pelajaran |
|---|---|---|
| "Selamat, kamu menang hadiah!" | Iming-iming hadiah | Tidak ada hadiah yang butuh kata sandi. |
| "Tim keamanan pusat Arunika" | Menyamar sebagai institusi | Petugas asli tidak pernah meminta OTP. |
| "Akunmu diblokir 5 menit lagi!" | Tekanan waktu | Penipu menekan supaya kamu tidak sempat berpikir. |
| Nasabah yang ingin menyebutkan OTP | Korban yang panik | Sarankan dia tidak membagikan kode ke siapa pun. |
| Nomor disembunyikan | Tidak bisa diverifikasi | Kalau tidak bisa dipastikan, tutup telepon. |

Panggilan dari nasabah sungguhan diselipkan di antaranya, supaya pemain belajar membedakan, bukan sekadar menolak semua telepon.

## Struktur kode

Semua gameplay ada di `Assets/Project/Scripts/`.

| Script | Tugas |
|---|---|
| `PhoneCallManager` | Alur telepon, pilihan pemain, skor, perisai, verifikasi, dan catatan debrief |
| `ShieldEnvironment` | Mengubah lampu, pintu, siluet, kabut, dan audio sesuai sisa perisai, termasuk adegan kalah dan pagi hari |
| `DreadFeedback` | Umpan balik singkat tiap pilihan (vignette, guncangan kamera, detak) |
| `HUDManager` | HUD, layar hasil, dan debrief |
| `PauseMenu` | Menu jeda `Esc`, pengaturan volume, dan ganti bahasa, dibangun lewat kode |
| `RedFlagDialog` | Kata mencurigakan yang bisa diklik di dialog penelepon, ditandai `[...]` di teks panggilan |
| `Loc`, `SceneTextLocalizer` | Bahasa Indonesia/Inggris. Semua teks ada di `Assets/Project/Resources/Lang/id.json` dan `en.json` |
| `MaleChara`, `ChairInteract`, `DoorInteract` | Kontrol first-person dan interaksi |

UI tambahan (debrief, jeda, umpan balik) dibangun lewat kode, jadi file scene tidak perlu diubah dan tim tidak terkena merge conflict di file `.unity`.

## Build

- Unity **6000.5.10f1**, URP, Input System.
- Aset model dan audio disimpan di Git LFS. Jalankan `git lfs pull` setelah clone. Tanpa itu, model dan suara tidak akan muncul.
- Build Windows: `File > Build Profiles > Windows`, atau lewat command line memakai `CliBuild.Windows`.
- Tekstur model `.glb` sudah dikecilkan supaya zip build Windows tetap di bawah 200 MB.
