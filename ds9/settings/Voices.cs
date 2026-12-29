// Voices.cs -- what the settings program knows about eSpeak DS9 voices, without any window:
// the languages in espeak-data (grouped by continent), the variants, the SAPI5 voices
// registered now, the user's base settings, and the registration itself.
// A registered voice is a pair language + variant, as in the original eSpeak (author, 2026-12-29):
// token eSpeakDS9_<language>[_<variant>], name "eSpeak DS9 <language>[ + <variant>]",
// VoiceName "<language>[+<variant>]" (espeak_SetVoiceByName understands the +).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace EspeakDs9
{
    sealed class Language
    {
        public string Code;       // the voice file name: hr, en-us, zh-yue
        public string Continent;  // Croatian key, see Continents
        public string Name;       // Croatian key
    }

    sealed class VoiceEntry
    {
        public string Key, Name, VoiceName, LanguageCode, Variant;
        public string Source;   // a user variant file to copy when registering
    }

    static class Voices
    {
        public const string Clsid = "{FF1D7416-98A7-4599-888D-C7CEAF768993}";
        public const string KeyPrefix = "eSpeakDS9_";
        public const string SettingsKey = @"Software\Nemoviz\eSpeak DS9";
        const string TokensPath = @"SOFTWARE\Microsoft\Speech\Voices\Tokens";

        public static readonly string[] Continents = { "Europa", "Azija", "Afrika", "Amerika", "Ostali jezici" };

        // Voice file -> continent and Croatian name. A voice file that is not here goes to
        // "Ostali jezici" under its own name, so a new language is never hidden.
        static readonly string[,] known = {
            { "an", "Europa", "aragonski" }, { "bg", "Europa", "bugarski" }, { "bs", "Europa", "bosanski" },
            { "ca", "Europa", "katalonski" }, { "cs", "Europa", "češki" }, { "cy", "Europa", "velški" },
            { "da", "Europa", "danski" }, { "de", "Europa", "njemački" }, { "el", "Europa", "grčki" },
            { "en", "Europa", "engleski" }, { "en-n", "Europa", "engleski (sjeverna Engleska)" },
            { "en-rp", "Europa", "engleski (Received Pronunciation)" }, { "en-sc", "Europa", "engleski (Škotska)" },
            { "en-wm", "Europa", "engleski (West Midlands)" }, { "es", "Europa", "španjolski" },
            { "et", "Europa", "estonski" }, { "eu", "Europa", "baskijski" }, { "fi", "Europa", "finski" },
            { "fr", "Europa", "francuski" }, { "fr-be", "Europa", "francuski (Belgija)" }, { "ga", "Europa", "irski" },
            { "gd", "Europa", "škotski gaelski" }, { "hr", "Europa", "hrvatski" }, { "hu", "Europa", "mađarski" },
            { "is", "Europa", "islandski" }, { "it", "Europa", "talijanski" }, { "lt", "Europa", "litavski" },
            { "lv", "Europa", "latvijski" }, { "mk", "Europa", "makedonski" }, { "nl", "Europa", "nizozemski" },
            { "no", "Europa", "norveški" }, { "pl", "Europa", "poljski" }, { "pt-pt", "Europa", "portugalski (Portugal)" },
            { "ro", "Europa", "rumunjski" }, { "ru", "Europa", "ruski" }, { "sk", "Europa", "slovački" },
            { "sl", "Europa", "slovenski" }, { "sq", "Europa", "albanski" }, { "sr", "Europa", "srpski" },
            { "sv", "Europa", "švedski" },
            { "as", "Azija", "asamski" }, { "az", "Azija", "azerbajdžanski" }, { "bn", "Azija", "bengalski" },
            { "fa", "Azija", "perzijski" }, { "fa-pin", "Azija", "perzijski (latinica)" }, { "gu", "Azija", "gudžaratski" },
            { "hi", "Azija", "hindski" }, { "hy", "Azija", "armenski" }, { "hy-west", "Azija", "armenski (zapadni)" },
            { "id", "Azija", "indonezijski" }, { "ka", "Azija", "gruzijski" }, { "kn", "Azija", "kanada" },
            { "ko", "Azija", "korejski" }, { "ku", "Azija", "kurdski" }, { "ml", "Azija", "malajalamski" },
            { "ms", "Azija", "malajski" }, { "ne", "Azija", "nepalski" }, { "or", "Azija", "orija" },
            { "pa", "Azija", "pandžapski" }, { "si", "Azija", "sinhaleški" }, { "ta", "Azija", "tamilski" },
            { "te", "Azija", "teluški" }, { "tr", "Azija", "turski" }, { "ur", "Azija", "urdski" },
            { "vi", "Azija", "vijetnamski" }, { "vi-hue", "Azija", "vijetnamski (Hue)" },
            { "vi-sgn", "Azija", "vijetnamski (Saigon)" }, { "zh", "Azija", "kineski (mandarinski)" },
            { "zh-yue", "Azija", "kineski (kantonski)" },
            { "af", "Afrika", "afrikaans" }, { "am", "Afrika", "amharski" }, { "sw", "Afrika", "svahili" },
            { "en-us", "Amerika", "engleski (SAD)" }, { "en-wi", "Amerika", "engleski (Zapadna Indija)" },
            { "es-la", "Amerika", "španjolski (Latinska Amerika)" }, { "kl", "Amerika", "grenlandski" },
            { "nci", "Amerika", "klasični nahuatl" }, { "pap", "Amerika", "papiamento" },
            { "pt", "Amerika", "portugalski (Brazil)" },
            { "eo", "Ostali jezici", "esperanto" }, { "grc", "Ostali jezici", "starogrčki" },
            { "jbo", "Ostali jezici", "lojban" }, { "la", "Ostali jezici", "latinski" },
            { "lfn", "Ostali jezici", "lingua franca nova" },
        };

        public static string DataDir { get { return AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\'); } }
        static string VoicesDir { get { return Path.Combine(DataDir, @"espeak-data\voices"); } }

        /// <summary>Every language voice in espeak-data, without variants and mbrola voices.</summary>
        public static List<Language> Languages()
        {
            var r = new List<Language>();
            if (!Directory.Exists(VoicesDir)) return r;
            foreach (string f in Directory.GetFiles(VoicesDir, "*", SearchOption.AllDirectories))
            {
                string rel = f.Substring(VoicesDir.Length + 1);
                if (rel.StartsWith("!v") || rel.StartsWith("mb") || rel.StartsWith("default")) continue;
                string code = Path.GetFileName(f);
                var l = new Language { Code = code, Continent = "Ostali jezici", Name = code };
                for (int i = 0; i < known.GetLength(0); i++)
                    if (known[i, 0] == code) { l.Continent = known[i, 1]; l.Name = known[i, 2]; break; }
                r.Add(l);
            }
            r.Sort((a, b) => string.Compare(L.T(a.Name), L.T(b.Name), StringComparison.CurrentCulture));
            return r;
        }

        public const string UserPrefix = "user\\";

        /// <summary>The user's own variants (made in the editor): Documents\eSpeak DS9.
        /// When a voice with one is registered, the file is copied to espeak-data\voices\!v\user.</summary>
        public static string UserVariantsDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "eSpeak DS9"); } }
        public static string BuiltInVariantsDir { get { return Path.Combine(VoicesDir, "!v"); } }

        /// <summary>A name the engine and the registry can take: ASCII letters, digits, - and _, up to 30.</summary>
        public static bool ValidVariantName(string n)
        {
            if (string.IsNullOrEmpty(n) || n.Length > 30) return false;
            foreach (char c in n) if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_')) return false;
            return true;
        }

        /// <summary>The variants: built-in ones (espeak-data\voices\!v) by name, then the user's
        /// own as user\name. Value: the file.</summary>
        public static List<KeyValuePair<string, string>> Variants()
        {
            var r = new List<KeyValuePair<string, string>>();
            var names = new List<string>();
            if (Directory.Exists(BuiltInVariantsDir)) foreach (string f in Directory.GetFiles(BuiltInVariantsDir)) names.Add(Path.GetFileName(f));
            names.Sort(StringComparer.OrdinalIgnoreCase);
            foreach (string n in names) r.Add(new KeyValuePair<string, string>(n, Path.Combine(BuiltInVariantsDir, n)));
            names.Clear();
            try { if (Directory.Exists(UserVariantsDir)) foreach (string f in Directory.GetFiles(UserVariantsDir)) if (ValidVariantName(Path.GetFileName(f))) names.Add(Path.GetFileName(f)); } catch { }
            names.Sort(StringComparer.OrdinalIgnoreCase);
            foreach (string n in names) r.Add(new KeyValuePair<string, string>(UserPrefix + n, Path.Combine(UserVariantsDir, n)));
            return r;
        }

        public static string VariantDisplay(string variant)
        {
            return variant.StartsWith(UserPrefix) ? L.F("{0} (vlastita)", variant.Substring(UserPrefix.Length)) : variant;
        }

        public static VoiceEntry Make(string code, string variant)
        {
            bool v = !string.IsNullOrEmpty(variant);
            return new VoiceEntry
            {
                Key = KeyPrefix + code + (v ? "_" + variant.Replace('\\', '_') : ""),
                Name = "eSpeak DS9 " + code + (v ? " + " + (variant.StartsWith(UserPrefix) ? variant.Substring(UserPrefix.Length) : variant) : ""),
                VoiceName = code + (v ? "+" + variant : ""),
                LanguageCode = code,
                Variant = v ? variant : null,
            };
        }

        // ---------- registered voices ----------

        static bool EngineRegistered(RegistryView view)
        {
            using (var b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
            using (var k = b.OpenSubKey(@"SOFTWARE\Classes\CLSID\" + Clsid + @"\InprocServer32"))
                return k != null;
        }

        /// <summary>The eSpeak DS9 voices registered for all users (64-bit and 32-bit views together).</summary>
        public static List<VoiceEntry> Registered()
        {
            var r = new List<VoiceEntry>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (RegistryView view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                using (var b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                using (var t = b.OpenSubKey(TokensPath))
                {
                    if (t == null) continue;
                    foreach (string name in t.GetSubKeyNames())
                    {
                        if (!name.StartsWith(KeyPrefix, StringComparison.OrdinalIgnoreCase) || !seen.Add(name)) continue;
                        using (var k = t.OpenSubKey(name))
                        {
                            var e = new VoiceEntry { Key = name };
                            e.Name = (k.GetValue("") as string) ?? name;
                            e.VoiceName = (k.GetValue("VoiceName") as string) ?? "";
                            int plus = e.VoiceName.IndexOf('+');
                            e.LanguageCode = plus >= 0 ? e.VoiceName.Substring(0, plus) : e.VoiceName;
                            e.Variant = plus >= 0 ? e.VoiceName.Substring(plus + 1) : null;
                            r.Add(e);
                        }
                    }
                }
            }
            r.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            return r;
        }

        // ---------- registration (runs elevated: the program started again with /apply <file>) ----------

        /// <summary>Lines of the request file: "add|key|voicename[|user variant file to copy]", "remove|key", "copy|user variant file|name" (a registered user variant saved again).</summary>
        public static int ApplyRequest(string file)
        {
            int errors = 0;
            foreach (string line in File.ReadAllLines(file, Encoding.UTF8))
            {
                string[] p = line.Split('|');
                if (p.Length == 3 && p[0] == "copy") { try { CopyUserVariant(p[1], UserPrefix + p[2]); } catch { errors++; } continue; }
                if (p.Length < 2 || !p[1].StartsWith(KeyPrefix, StringComparison.Ordinal) || p[1].IndexOf('\\') >= 0) continue;
                foreach (RegistryView view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
                {
                    try
                    {
                        if (p[0] == "remove") Remove(view, p[1]);
                        else if (p[0] == "add" && p.Length >= 3)
                        {
                            if (p.Length >= 4 && p[3].Length > 0 && view == RegistryView.Registry64) CopyUserVariant(p[3], p[2].Substring(p[2].IndexOf('+') + 1));
                            if (EngineRegistered(view)) Add(view, p[1], p[2]);
                        }
                    }
                    catch { errors++; }
                }
            }
            return errors == 0 ? 0 : 1;
        }

        /// <summary>Copies a user variant into espeak-data\voices\!v\user (variant = user\name).</summary>
        static void CopyUserVariant(string source, string variant)
        {
            if (!variant.StartsWith(UserPrefix) || !ValidVariantName(variant.Substring(UserPrefix.Length))) return;
            string dir = Path.Combine(BuiltInVariantsDir, "user");
            Directory.CreateDirectory(dir);
            File.Copy(source, Path.Combine(dir, variant.Substring(UserPrefix.Length)), true);
        }

        /// <summary>Is this user variant used by a registered voice (copied into the engine's folder)?</summary>
        public static bool UserVariantInstalled(string name)
        {
            return File.Exists(Path.Combine(Path.Combine(BuiltInVariantsDir, "user"), name));
        }

        static void Remove(RegistryView view, string key)
        {
            using (var b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
            using (var t = b.OpenSubKey(TokensPath, true))
                if (t != null && t.OpenSubKey(key) != null) t.DeleteSubKeyTree(key);
        }

        static void Add(RegistryView view, string key, string voiceName)
        {
            int plus = voiceName.IndexOf('+');
            string code = plus >= 0 ? voiceName.Substring(0, plus) : voiceName;
            string variant = plus >= 0 ? voiceName.Substring(plus + 1) : null;
            VoiceEntry e = Make(code, variant);
            using (var b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
            using (var k = b.CreateSubKey(TokensPath + "\\" + key))
            using (var a = k.CreateSubKey("Attributes"))
            {
                k.SetValue("", e.Name);
                k.SetValue("CLSID", Clsid);
                k.SetValue("Path", DataDir);
                k.SetValue("VoiceName", e.VoiceName);
                a.SetValue("Name", e.Name);
                a.SetValue("Gender", VariantGender(variant));
                a.SetValue("Age", "Adult");
                a.SetValue("Vendor", "eSpeak DS9");
                string lcid = Lcid(code);
                if (lcid != null) a.SetValue("Language", lcid);
            }
        }

        /// <summary>SAPI language attribute (LCID in hex) for a voice file name, or null.</summary>
        public static string Lcid(string code)
        {
            foreach (string c in new[] { code, code.Split('-')[0] })
            {
                try
                {
                    int id = CultureInfo.CreateSpecificCulture(c).LCID;
                    if (id != 0x1000 && id != 0x7F) return id.ToString("x");
                }
                catch { }
            }
            return null;
        }

        static string VariantGender(string variant)
        {
            if (variant != null)
            {
                try
                {
                    foreach (string l in File.ReadAllLines(Path.Combine(VoicesDir, @"!v\" + variant)))
                        if (l.TrimStart().StartsWith("gender", StringComparison.OrdinalIgnoreCase))
                            return l.IndexOf("female", StringComparison.OrdinalIgnoreCase) >= 0 ? "Female" : "Male";
                }
                catch { }
            }
            return "Male";
        }

        // ---------- the user's base settings (read by the voice at every Speak) ----------

        public static int GetSetting(string name, int dflt)
        {
            using (var k = Registry.CurrentUser.OpenSubKey(SettingsKey))
            {
                object v = k == null ? null : k.GetValue(name);
                return v is int ? (int)v : dflt;
            }
        }

        public static string GetText(string name)
        {
            using (var k = Registry.CurrentUser.OpenSubKey(SettingsKey))
                return k == null ? null : k.GetValue(name) as string;
        }

        public static void SetText(string name, string value)
        {
            using (var k = Registry.CurrentUser.CreateSubKey(SettingsKey))
                k.SetValue(name, value ?? "", RegistryValueKind.String);
        }

        public static void SetSetting(string name, int value)
        {
            using (var k = Registry.CurrentUser.CreateSubKey(SettingsKey))
                k.SetValue(name, value, RegistryValueKind.DWord);
        }
    }
}
