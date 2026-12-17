using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public static class Loc
{
    public const string Indonesian = "id";
    public const string English = "en";
    const string LanguageKey = "nocallerid.language";
    static readonly string[] Languages = { Indonesian, English };

    [Serializable]
    class Entry
    {
        public string k;
        public string v;
    }

    [Serializable]
    class Table
    {
        public Entry[] strings;
        public Entry[] scene;
    }

    static readonly Dictionary<string, Dictionary<string, string>> json =
        new Dictionary<string, Dictionary<string, string>>();
    static readonly Dictionary<string, Dictionary<string, string>> sceneJson =
        new Dictionary<string, Dictionary<string, string>>();
    static readonly HashSet<string> warned = new HashSet<string>();
    static string language;
    static bool loaded;

    public static event Action Changed;

    static readonly string[][] BuiltIn =
    {
        new[] { "lang.toggle", "Bahasa: Indonesia", "Language: English" },
        new[] { "menu.settings", "PENGATURAN", "SETTINGS" },
        new[] { "menu.musicVolume", "Volume Musik", "Music Volume" },
        new[] { "menu.sfxVolume", "Volume Efek", "SFX Volume" },
        new[] { "call.unknownCaller", "NOMOR TIDAK DIKENAL", "UNKNOWN NUMBER" },
        new[] { "prompt.cctv", "Tekan [C] untuk memeriksa CCTV", "Press [C] to check CCTV" },
        new[]
        {
            "cctv.hint",
            "A / D = ganti kamera     C / Q / ESC = keluar",
            "A / D = switch camera     C / Q / ESC = exit",
        },
        new[] { "cctv.noSignal", "SINYAL HILANG", "NO SIGNAL" },
        new[] { "door.open", "Tekan [E] untuk membuka pintu", "Press [E] to open the door" },
        new[] { "door.close", "Tekan [E] untuk menutup pintu", "Press [E] to close the door" },
        new[] { "flags.hint", "Ketuk kata yang mencurigakan", "Tap the suspicious words" },
        new[] { "flags.found", "Tanda bahaya ditemukan: {0}", "Red flags found: {0}" },
        new[] { "flags.hit", "Tanda bahaya! +{0}", "Red flag! +{0}" },
        new[] { "flags.miss", "Bukan tanda bahaya -{0}", "Not a red flag -{0}" },
        new[]
        {
            "flags.summary",
            "Tanda bahaya: {0} dari {1} ditemukan",
            "Red flags: {0} of {1} found",
        },
        new[] { "flags.none", "Tidak ada tanda bahaya", "No red flags" },
        new[] { "hud.score", "Skor: {0}", "Score: {0}" },
        new[] { "hud.shieldsLeft", "Perisai tersisa: {0}", "Shields left: {0}" },
        new[] { "hud.win", "KAMU SELAMAT", "YOU SURVIVED" },
        new[] { "hud.lose", "MIMPI BURUK", "NIGHTMARE" },
        new[]
        {
            "hud.winLine",
            "Fajar menyingsing. Kamu aman malam ini.",
            "Dawn breaks. You stayed safe tonight.",
        },
        new[] { "hud.loseLine", "Sambungan terputus.", "The line went dead." },
        new[] { "hud.shieldsLabel", "PERISAI", "SHIELDS" },
        new[] { "hud.correctLabel", "BENAR", "CORRECT" },
        new[] { "hud.scoreLabel", "SKOR", "SCORE" },
        new[] { "hud.keyLesson", "PELAJARAN UTAMA", "KEY LESSON" },
        new[] { "hud.remember", "INGAT", "REMEMBER" },
        new[] { "hud.details", "RINCIAN", "DETAILS" },
        new[] { "hud.back", "KEMBALI", "BACK" },
        new[] { "hud.correct", "BENAR", "CORRECT" },
        new[] { "hud.wrong", "SALAH", "WRONG" },
        new[] { "hud.flags", "Tanda bahaya {0}/{1}", "Red flags {0}/{1}" },
        new[] { "hud.debriefHeader", "RINCIAN PANGGILAN", "CALL DEBRIEF" },
        new[] { "pause.title", "JEDA", "PAUSED" },
        new[] { "pause.resume", "LANJUTKAN", "RESUME" },
        new[] { "pause.menu", "MENU UTAMA", "MAIN MENU" },
        new[] { "pause.volume", "Volume: {0}%", "Volume: {0}%" },
        new[] { "quest.promptStand", "Tekan [Q] untuk berdiri", "Press [Q] to stand up" },
        new[] { "quest.promptTalk", "Tekan [E] untuk bicara", "Press [E] to talk" },
        new[] { "quest.show", "Tunjukkan catatan", "Show notebook" },
        new[] { "quest.leave", "Pergi", "Leave" },
        new[] { "officer.name", "PETUGAS EKSPEDISI", "EXPEDITION OFFICER" },
        new[]
        {
            "officer.greet",
            "Selamat malam. Ada yang bisa saya bantu?",
            "Good evening. How can I help you?",
        },
        new[]
        {
            "officer.wrong",
            "Maaf, itu bukan yang saya butuhkan.",
            "Sorry, that is not what I need.",
        },
        new[]
        {
            "officer.checking",
            "Sebentar, saya periksa nomor {0}...",
            "One moment, checking number {0}...",
        },
        new[] { "verify.checkCustomer", "Memeriksa data pelanggan", "Checking customer records" },
        new[]
        {
            "verify.dialOfficial",
            "Menghubungi nomor resmi {0}",
            "Dialing official number {0}",
        },
        new[]
        {
            "verify.hidden",
            "Nomor penelepon disembunyikan. Tidak bisa diverifikasi.",
            "The caller's number is hidden. Cannot be verified.",
        },
        new[]
        {
            "verify.legit",
            "Terverifikasi: panggilan ini sah.",
            "Verified: this call is legitimate.",
        },
        new[]
        {
            "verify.scam",
            "Tidak cocok dengan data resmi. Ini penipuan.",
            "Does not match official records. This is a scam.",
        },
        new[] { "night.title", "MALAM {0}", "NIGHT {0}" },
        new[] { "night.sub.1", "AWAL MULA", "THE BEGINNING" },
        new[] { "night.sub.2", "ADA YANG ANEH", "SOMETHING IS WRONG" },
        new[] { "night.sub.3", "DEAD OF NIGHT", "DEAD OF NIGHT" },
        new[]
        {
            "night.shift1",
            "Shift pertama. Semoga tenang.",
            "First shift. Hopefully it stays quiet.",
        },
        new[]
        {
            "night.shift2",
            "Kenapa suasana malam ini terasa berbeda?",
            "Why does tonight feel different?",
        },
        new[]
        {
            "night2.intro.1",
            "Shift malam keduaku dimulai. Setelah kejadian kemarin, aku jadi lebih waspada setiap kali telepon berdering.",
            "My second night shift is starting. After what happened yesterday, every ring makes me more alert.",
        },
        new[]
        {
            "night2.intro.2",
            "Tapi semoga teleponnya tidak aneh-aneh lagi seperti kemarin.",
            "I just hope the calls aren't strange again like yesterday.",
        },
        new[]
        {
            "night2.intro.3",
            "Aku harus tetap tenang dan memastikan urusan di kios beres satu per satu. Jangan sampai panik duluan.",
            "I need to stay calm and take care of things at the kiosk one at a time. No reason to panic yet.",
        },
        new[]
        {
            "night2.packageRemember",
            "Eh iya, baru ingat. Aku kan ada paket yang harus dikirim. Mumpung ada ekspedisi, aku kirim lewat sana saja deh.",
            "Oh, right! I just remembered I have a package to send. Since there's a courier office nearby, I might as well send it there.",
        },
        new[]
        {
            "night2.afterExpedition",
            "Orang itu benar-benar aneh...",
            "That person was really strange...",
        },
        new[]
        {
            "night2.returnThought",
            "Kalau memang aku datang sendiri, lalu siapa yang dia lihat?",
            "If I really came alone, then who did he see?",
        },
        new[] { "night2.anomaly.1", "APA YANG BARUSAN AKU LIHAT?!", "WHAT DID I JUST SEE?!" },
        new[]
        {
            "night2.anomaly.2",
            "Huft... mungkin aku cuma salah lihat.",
            "Phew... maybe I just imagined it.",
        },
        new[] { "night2.doorKnock.1.question", "Siapa, ya?", "Who could that be?" },
        new[]
        {
            "night2.doorKnock.1.empty",
            "Mungkin cuma orang lewat.",
            "Maybe it was just someone passing by.",
        },
        new[]
        {
            "night2.doorKnock.2.question",
            "Lho? Siapa sih malam-malam begini?",
            "Huh? Who's knocking this late at night?",
        },
        new[]
        {
            "night2.doorKnock.2.empty",
            "Aku yakin tadi ada yang mengetuk... tapi siapa?",
            "I'm sure someone knocked just now... but who?",
        },
        new[]
        {
            "night2.ship.01",
            "Malam, Kak. Mau kirim paket?",
            "Good evening! Sending a package?",
        },
        new[] { "night2.ship.02", "Iya, Pak. Ke Jakarta.", "Yes, sir. To Jakarta." },
        new[] { "night2.ship.03", "Baik. Isinya apa, Kak?", "Alright. What's inside?" },
        new[]
        {
            "night2.ship.04",
            "Baju sama beberapa barang.",
            "Some clothes and a few other things.",
        },
        new[] { "night2.ship.05", "Oh... bukan manusia, kan?", "Oh... it's not a person, is it?" },
        new[] { "night2.ship.06", "Hah? Bukan, Pak...", "Huh? No, sir..." },
        new[]
        {
            "night2.ship.07",
            "Bagus. Soalnya kemarin ada paket yang bergerak sendiri.",
            "Good. We had a package that moved on its own yesterday.",
        },
        new[] { "night2.ship.08", "...", "..." },
        new[]
        {
            "night2.ship.09",
            "Ini resinya, Kak. Kalau ada yang mengaku petugas lewat WhatsApp, jangan langsung percaya, Kak. Jangan kasih OTP atau klik link sembarangan.",
            "Here's your receipt. If someone contacts you on WhatsApp claiming to be a courier, don't trust them right away. Never share your OTP or click random links.",
        },
        new[] { "night2.ship.10", "Baik, Pak. Terima kasih.", "Alright, sir. Thank you." },
        new[]
        {
            "night2.ship.11",
            "Sama-sama. Oh iya, Kak...",
            "You're welcome. Oh, by the way...",
        },
        new[] { "night2.ship.12", "Iya, Pak?", "Yes, sir?" },
        new[]
        {
            "night2.ship.13",
            "Temannya nggak sekalian kirim paket?",
            "Isn't your friend sending a package too?",
        },
        new[] { "night2.ship.14", "Hah? Saya datang sendiri, Pak.", "Huh? I came alone, sir." },
        new[]
        {
            "night2.ship.15",
            "Oh... mungkin saya salah lihat. Hehehe.",
            "Oh... I must've seen someone else. Hehehe.",
        },
        new[] { "night2.ship.16", "Iya, Pak...", "Right..." },
        new[]
        {
            "night2.ship.17",
            "Terima kasih sudah menggunakan Ekspedisi Si Sesat!",
            "Thank you for choosing Si Sesat Express!",
        },
        new[] { "night2.ship.18", "...", "..." },
        new[]
        {
            "night2.ship.19",
            "Kami menjamin paket Anda tidak sampai, tetapi pengirimnya pasti sampai.",
            "We guarantee your package won't arrive, but the sender definitely will.",
        },
        new[] { "night2.ship.20", "Maksudnya, Pak?", "What do you mean, sir?" },
        new[]
        {
            "night2.ship.21",
            "Hahaha, slogan kami memang begitu, Kak.",
            "Hahaha, that's just our company slogan.",
        },
        new[]
        {
            "night2.ship.22",
            "Oh iya, Kak. Kalau nanti sampai rumah, jangan lupa hitung orang di dalam rumah, ya.",
            "Oh, one more thing. When you get home, don't forget to count how many people are in the house, okay?",
        },
        new[] { "night2.ship.23", "Hah?", "Huh?" },
        new[]
        {
            "night2.ship.24",
            "Takutnya ada yang ikut pulang.",
            "Wouldn't want someone coming home with you.",
        },
        new[]
        {
            "night.shift3",
            "Aku harus menyelesaikan shift ini secepatnya.",
            "I need to finish this shift as soon as possible.",
        },
        new[] { "night.shiftAgain", "Shift malam lagi dimulai.", "Another night shift begins." },
        new[]
        {
            "night3.intro.1",
            "Aku terus berhalusinasi dari kemarin, melihat hal-hal yang aneh.",
            "I keep hallucinating about strange things I saw yesterday.",
        },
        new[]
        {
            "night3.intro.2",
            "Tapi itu cukup membuatku terus mengingatnya dan menjadi paranoid.",
            "But I can't stop thinking about it, and it's making me paranoid.",
        },
        new[]
        {
            "night3.intro.3",
            "Aku menjadi takut untuk bekerja di shift malam.",
            "I'm becoming afraid to work the night shift.",
        },
        new[]
        {
            "night3.intro.4",
            "Hahh.. tapi tidak ada pilihan lain, ayo lanjut bekerja.",
            "Sigh... but I have no other choice. Let's get back to work.",
        },
        new[]
        {
            "night3.workDone",
            "Kenapa perasaanku tidak enak? Aku jadi was-was dan tidak fokus bekerja.",
            "Why do I feel so uneasy? I'm getting paranoid and can't focus on my work.",
        },
        new[]
        {
            "night3.cctv.clear",
            "Tidak ada apa-apa, mungkin aku terlalu memikirkannya.",
            "There's nothing there. Maybe I'm overthinking it.",
        },
        new[] { "night3.cctv.unknown", "???", "???" },
        new[] { "night3.cctv.sound", "Suara apa itu?", "What was that sound?" },
        new[] { "night3.cctv.afterScare.1", "Apa itu barusan??", "What was that just now??" },
        new[]
        {
            "night3.cctv.afterScare.2",
            "CCTV-nya jadi rusak, aku harus pergi ke belakang untuk mengecek apa yang terjadi.",
            "The CCTV is broken. I need to go to the back and check what happened.",
        },
        new[]
        {
            "night3.objective.sitWork",
            "Duduk di kursi dan kerjakan laporan di komputer [E]",
            "Sit in the chair and work on the report [E]",
        },
        new[] { "night3.objective.checkAgain", "Periksa CCTV lagi", "Check the CCTV again" },
        new[]
        {
            "night3.objective.checkBack",
            "Periksa bagian belakang toko",
            "Check the back of the store",
        },
        new[] { "mono.skip", "KLIK DI MANA SAJA UNTUK SKIP", "CLICK ANYWHERE TO SKIP" },
        new[]
        {
            "night.workRequired",
            "Selesaikan laporan di komputer [E]",
            "Finish the report at the computer [E]",
        },
        new[]
        {
            "computer.promptBoth",
            "Selesaikan laporan [E]  |  Buka CCTV [C]",
            "Finish report [E]  |  Open CCTV [C]",
        },
        new[]
        {
            "computer.promptCctv",
            "Laporan sudah selesai  |  Buka CCTV [C]",
            "Report complete  |  Open CCTV [C]",
        },
        new[] { "computer.closeShift", "[E] Tutup Shift", "[E] End Shift" },
        new[] { "computer.work", "[E] Kerja", "[E] Work" },
        new[] { "computer.cctv", "[C] Cek CCTV", "[C] Check CCTV" },
        new[] { "computer.work.night3", "[E] Kerja", "[E] Work" },
        new[] { "computer.working", "Mengerjakan laporan...", "Working on the report..." },
        new[] { "obj.work", "Kerjakan laporan di komputer", "Work on the report at the computer" },
        new[]
        {
            "mono.n1.workStart",
            "Oke, waktunya ngerjain laporan.",
            "Okay, time to get this report done.",
        },
        new[]
        {
            "mono.n1.end",
            "Akhirnya selesai juga. Waktunya pulang.",
            "Finally done. Time to go home.",
        },
        new[] { "objective.caption", "TUJUAN", "OBJECTIVE" },
        new[] { "notebook.title", "BUKU CATATAN", "NOTEBOOK" },
        new[] { "ark.obj.enter", "Masuk ke kios", "Enter the kiosk" },
        new[] { "ark.obj.prepare", "Siapkan tempat kerjamu", "Prepare your workstation" },
        new[] { "ark.obj.closeDoor", "Tutup pintu kios [E]", "Close the kiosk door [E]" },
        new[] { "ark.obj.lightOn", "Nyalakan lampu kios [F]", "Turn on the kiosk lights [F]" },
        new[] { "ark.obj.sit", "Duduk di kursi [E]", "Sit in the chair [E]" },
        new[] { "ark.obj.lightsBack", "Nyalakan kembali lampu [F]", "Turn the lights back on [F]" },
        new[] { "ark.obj.standUp", "Berdiri [Q]", "Stand up [Q]" },
        new[] { "ark.obj.backDesk", "Kembali ke kursi [E]", "Return to the chair [E]" },
        new[] { "poster.title", "PENGINGAT KEAMANAN", "SECURITY REMINDER" },
        new[] { "poster.brand", "ARUNIKA EXPRESS", "ARUNIKA EXPRESS" },
        new[]
        {
            "poster.objectiveRead",
            "Periksa poster di dinding",
            "Read the poster on the wall",
        },
        new[] { "poster.prompt", "E — Baca Poster", "E — Read Poster" },
        new[]
        {
            "poster.rule1",
            "Jangan pernah membagikan OTP atau kode verifikasi",
            "Never share your OTP or verification code",
        },
        new[]
        {
            "poster.rule2",
            "Petugas resmi tidak akan pernah meminta kata sandimu",
            "Official staff will never ask for your password",
        },
        new[]
        {
            "poster.rule3",
            "Selalu verifikasi permintaan mencurigakan lewat kanal resmi",
            "Always verify suspicious requests through official channels",
        },
        new[] { "poster.close", "TUTUP", "CLOSE" },
        new[] { "ark.obj.answer", "Angkat telepon [E]", "Answer the phone [E]" },
        new[] { "night2.obj.goDoor", "Pergi ke pintu kios", "Go to the kiosk door" },
        new[] { "night2.obj.openDoor", "Buka pintu kios [E]", "Open the kiosk door [E]" },
        new[] { "night2.obj.sendPackage", "Kirim paket [E]", "Send the package [E]" },
        new[] { "night2.obj.continueWorking", "Lanjutkan bekerja", "Continue working" },
        new[] { "night2.obj.exitKiosk", "Keluar dari kios", "Leave the kiosk" },
        new[] { "ark.obj.checkCCTV", "Periksa CCTV", "Check the CCTV" },
        new[] { "ark.obj.exitCCTV", "Keluar dari CCTV", "Exit the CCTV" },
        new[]
        {
            "night2.outro.1",
            "Huft... malam ini benar-benar aneh.",
            "Phew... tonight was really strange.",
        },
        new[]
        {
            "night2.outro.2",
            "Mulai dari sosok tadi, sampai ucapan Officer itu...",
            "From that figure earlier, to what the Officer said...",
        },
        new[]
        {
            "night2.outro.3",
            "Sudahlah. Mungkin aku cuma terlalu lelah.",
            "Enough. Maybe I'm just too tired.",
        },
        new[]
        {
            "night2.outro.4",
            "Besok harus tetap kerja. Semoga malam berikutnya lebih tenang.",
            "Tomorrow I still have to work. Hope the next night is quieter.",
        },
        new[]
        {
            "night2.shield1.1",
            "Kok pintunya kebuka? Semalem perasaan udah ketutup deh.",
            "Why is the door open? I thought I closed it last night.",
        },
        new[]
        {
            "night2.shield1.2",
            "Langitnya juga makin merah dan aneh... Ada sesuatu yang nggak beres.",
            "The sky looks even redder and stranger... Something isn't right.",
        },
        new[]
        {
            "ark.obj.verifyTrack",
            "Verifikasi nomor resi di kantor ekspedisi",
            "Verify the tracking number at the expedition office",
        },
        new[] { "ark.obj.goOffice", "Pergi ke kantor ekspedisi", "Go to the expedition office" },
        new[]
        {
            "ark.obj.talkOfficer",
            "Bicara dengan petugas ekspedisi [E]",
            "Talk to the expedition officer [E]",
        },
        new[] { "ark.obj.backKiosk", "Kembali ke kios", "Return to the kiosk" },
        new[] { "ark.banner.doneTitle", "INVESTIGASI SELESAI", "INVESTIGATION COMPLETE" },
        new[]
        {
            "ark.banner.doneBody",
            "Nomor resi tidak ditemukan. Penelepon kemungkinan besar penipu.",
            "The tracking number could not be found. The caller was likely a scammer.",
        },
        new[]
        {
            "ark.banner.notebookBody",
            "Nomor resi tersimpan: {0}",
            "Tracking number saved: {0}",
        },
        new[]
        {
            "ark.officer.notFound",
            "Nomor resinya tidak ditemukan di sistem kami.",
            "The tracking number could not be found in our system.",
        },
        new[]
        {
            "ark.officer.packageDetails",
            "Boleh saya tahu apa yang penelepon itu minta? Kami perlu memastikan tidak ada biaya tambahan atau data pribadi yang diminta di luar prosedur.",
            "Could you tell me what the caller asked for? We need to make sure they did not request an extra payment or personal information outside our procedures.",
        },
        new[]
        {
            "ark.officer.noPhonePay",
            "Kami juga tidak pernah meminta pembayaran melalui telepon pribadi.",
            "We never ask for payment through a personal phone call.",
        },
        new[]
        {
            "ark.officer.safeSteps",
            "Kalau paket tidak tercatat, jangan kirim uang atau kode verifikasi. Simpan nomor yang menghubungi dan laporkan melalui kanal resmi.",
            "If the package is not in our system, do not send money or verification codes. Keep the caller's number and report it through an official channel.",
        },
        new[]
        {
            "ark.officer.useOfficial",
            "Kalau ada masalah pengiriman, silakan periksa melalui aplikasi atau situs resmi.",
            "For delivery problems, please check through the official app or website.",
        },
        new[] { "ark.note.tracking", "Nomor resi: {0}", "Tracking no.: {0}" },
        new[] { "ark.clock.1", "22.00", "10:00 PM" },
        new[] { "ark.clock.2", "23.00", "11:00 PM" },
        new[] { "ark.clock.3", "00.00", "12:00 AM" },
    };

    static Dictionary<string, Dictionary<string, string>> builtIn;

    public static string Language
    {
        get
        {
            EnsureLoaded();
            return language;
        }
    }

    public static string T(string key) => TIn(Language, key);

    public static string T(string key, params object[] args) => string.Format(T(key), args);

    public static string TIn(string code, string key)
    {
        EnsureLoaded();
        if (Array.IndexOf(Languages, code) < 0)
            code = Indonesian;
        string other = code == Indonesian ? English : Indonesian;

        if (Lookup(code, key, out string value, true))
            return value;
        Warn(code, key);
        if (Lookup(other, key, out value, true))
            return value;
        return key;
    }

    public static bool Has(string key)
    {
        EnsureLoaded();
        return Lookup(language, key, out _, true);
    }

    public static string TranslateValue(string source)
    {
        EnsureLoaded();
        if (string.IsNullOrEmpty(source))
            return null;

        foreach (string sourceLanguage in Languages)
        {
            if (json.TryGetValue(sourceLanguage, out Dictionary<string, string> sourceMap))
                foreach (KeyValuePair<string, string> entry in sourceMap)
                    if (
                        string.Equals(entry.Value, source, StringComparison.OrdinalIgnoreCase)
                        && json[language].TryGetValue(entry.Key, out string jsonTranslated)
                    )
                        return jsonTranslated;

            if (builtIn.TryGetValue(sourceLanguage, out Dictionary<string, string> builtInMap))
                foreach (KeyValuePair<string, string> entry in builtInMap)
                    if (
                        string.Equals(entry.Value, source, StringComparison.OrdinalIgnoreCase)
                        && builtIn[language].TryGetValue(entry.Key, out string builtInTranslated)
                    )
                        return builtInTranslated;
        }

        return null;
    }

    static bool Lookup(string code, string key, out string value, bool useBuiltIn)
    {
        if (json.TryGetValue(code, out var map) && map.TryGetValue(key, out value))
            return true;
        if (useBuiltIn && builtIn.TryGetValue(code, out var bi) && bi.TryGetValue(key, out value))
            return true;
        value = null;
        return false;
    }

    static void Warn(string code, string key)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (warned.Add(code + "|" + key))
            Debug.LogWarning(
                $"[Loc] Kunci '{key}' tidak ada di {code}.json. Tambahkan ke \"strings\" di Resources/Lang/{code}.json"
            );
#endif
    }

    public static string SceneText(string source)
    {
        EnsureLoaded();
        return sceneJson[language].TryGetValue(Normalize(source), out string value) ? value : null;
    }

    public static bool HasSceneText(string source)
    {
        EnsureLoaded();
        return sceneJson[language].ContainsKey(Normalize(source));
    }

    public static void Toggle()
    {
        int next = (Array.IndexOf(Languages, Language) + 1) % Languages.Length;
        Set(Languages[next]);
    }

    public static void Set(string code)
    {
        if (Array.IndexOf(Languages, code) < 0)
            code = Indonesian;
        PlayerPrefs.SetString(LanguageKey, code);
        PlayerPrefs.Save();
        Load(code);
        Changed?.Invoke();
    }

    static void EnsureLoaded()
    {
        if (!loaded)
            Load(PlayerPrefs.GetString(LanguageKey, Indonesian));
    }

    static void Load(string code)
    {
        if (Array.IndexOf(Languages, code) < 0)
            code = Indonesian;
        language = code;
        loaded = true;

        json.Clear();
        sceneJson.Clear();
        foreach (string lang in Languages)
        {
            Table table = ReadTable(lang);
            json[lang] = ToDictionary(table.strings, false);
            sceneJson[lang] = ToDictionary(table.scene, true);
        }

        builtIn = new Dictionary<string, Dictionary<string, string>>
        {
            [Indonesian] = new Dictionary<string, string>(),
            [English] = new Dictionary<string, string>(),
        };
        foreach (string[] row in BuiltIn)
        {
            builtIn[Indonesian][row[0]] = row[1];
            builtIn[English][row[0]] = row[2];
        }
    }

    static Table ReadTable(string code)
    {
        TextAsset asset = Resources.Load<TextAsset>("Lang/" + code);
        if (!asset)
        {
            Debug.LogError($"Missing language file Resources/Lang/{code}.json");
            return new Table();
        }
        return JsonUtility.FromJson<Table>(asset.text) ?? new Table();
    }

    static Dictionary<string, string> ToDictionary(Entry[] entries, bool normalizeKeys)
    {
        var map = new Dictionary<string, string>();
        if (entries == null)
            return map;
        foreach (Entry entry in entries)
            if (!string.IsNullOrEmpty(entry.k))
                map[normalizeKeys ? Normalize(entry.k) : entry.k] = entry.v ?? "";
        return map;
    }

    public static string Audit()
    {
        Load(PlayerPrefs.GetString(LanguageKey, Indonesian));
        var sb = new StringBuilder();
        sb.AppendLine("=== AUDIT BAHASA ===");
        AuditPair(sb, "strings", json[Indonesian], json[English]);
        AuditPair(sb, "scene", sceneJson[Indonesian], sceneJson[English]);

        var missingBuiltIn = new List<string>();
        foreach (string[] row in BuiltIn)
        {
            if (!json[Indonesian].ContainsKey(row[0]))
                missingBuiltIn.Add("id:" + row[0]);
            if (!json[English].ContainsKey(row[0]))
                missingBuiltIn.Add("en:" + row[0]);
        }
        sb.AppendLine(
            "\nKunci yang dipakai kode tapi belum ada di JSON (sudah ditutup tabel bawaan, sebaiknya tetap ditambahkan): "
                + (missingBuiltIn.Count == 0 ? "tidak ada" : string.Join(", ", missingBuiltIn))
        );
        return sb.ToString();
    }

    static void AuditPair(
        StringBuilder sb,
        string name,
        Dictionary<string, string> id,
        Dictionary<string, string> en
    )
    {
        var onlyId = new List<string>();
        var onlyEn = new List<string>();
        foreach (string k in id.Keys)
            if (!en.ContainsKey(k))
                onlyId.Add(k);
        foreach (string k in en.Keys)
            if (!id.ContainsKey(k))
                onlyEn.Add(k);

        sb.AppendLine($"\n[{name}] id.json = {id.Count} entri, en.json = {en.Count} entri");
        sb.AppendLine($"Ada di id.json tapi TIDAK ada di en.json ({onlyId.Count}):");
        foreach (string k in onlyId)
            sb.AppendLine("   - " + k);
        sb.AppendLine($"Ada di en.json tapi TIDAK ada di id.json ({onlyEn.Count}):");
        foreach (string k in onlyEn)
            sb.AppendLine("   - " + k);
    }

    static readonly System.Text.RegularExpressions.Regex Spaces =
        new System.Text.RegularExpressions.Regex(@"[ \t]+");

    static string Normalize(string text) =>
        Spaces.Replace((text ?? "").Replace("\r", ""), " ").Trim();
}
