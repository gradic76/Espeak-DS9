// Variant.cs -- an eSpeak variant file (espeak-data\voices\!v) as editable parameters.
// Only the attributes that shape the sound are edited (pitch, speed, the nine formants,
// voicing, consonants, roughness, flutter, echo, breath); every other line (name, gender,
// tone, klatt, stress, intonation, comments) is kept as it was. A line is written only if the
// file had it or a value on it was changed, so untouched attributes keep the engine's own
// (language) defaults. Meaning and limits follow voices.cpp and wavegen.cpp of eSpeak 1.48.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace EspeakDs9
{
    sealed class Param
    {
        public string Line;     // pitch, speed, formant3, breath...
        public int Index;       // value position on the line
        public string Label;    // Croatian, through L
        public int Min, Max, Default;
    }

    sealed class Variant
    {
        static readonly int[] formantHeight = { 102, 100, 94, 91, 78, 78, 100, 100, 100 };   // engine defaults as percent
        static readonly int[] formantWidth = { 109, 100, 100, 125, 134, 134, 100, 100, 100 };

        public static readonly List<Param> Params = MakeParams();

        static List<Param> MakeParams()
        {
            var p = new List<Param>();
            Action<string, int, string, int, int, int> add = (line, ix, label, min, max, d) =>
                p.Add(new Param { Line = line, Index = ix, Label = label, Min = min, Max = max, Default = d });
            add("pitch", 0, L.T("Visina, osnovna (Hz)"), 20, 400, 82);
            // DS9: names by what each value does, after eSpeak's docs/voices.html (author, 2027-01-01)
            add("pitch", 1, L.T("Raspon melodije (Hz)"), 20, 600, 118);
            add("speed", 0, L.T("Brzina (posto)"), 30, 400, 100);
            for (int f = 0; f <= 8; f++)
            {
                // formant 0 a low layer, 1-3 the vowels, 4-5 the voice's colour, 6-8 weak high clarity
                string role = f == 0 ? L.T("Dubina") : f <= 3 ? L.T("Samoglasnici") : f <= 5 ? L.T("Boja glasa") : L.T("Jasnoća");
                add("formant" + f, 0, L.F("{0} (formant {1}), frekvencija (posto)", role, f), 0, 400, 100);
                add("formant" + f, 1, L.F("{0} (formant {1}), jačina (posto)", role, f), 0, 400, formantHeight[f]);
                add("formant" + f, 2, L.F("{0} (formant {1}), širina (posto)", role, f), 0, 400, formantWidth[f]);
            }
            add("voicing", 0, L.T("Jačina samoglasnika (posto)"), 0, 400, 100);
            add("consonants", 0, L.T("Bezvučni suglasnici, s i t (posto)"), 0, 400, 90);
            add("consonants", 1, L.T("Šum zvučnih suglasnika, z i d (posto)"), 0, 400, 100);
            add("roughness", 0, L.T("Hrapavost, škripav glas"), 0, 7, 2);
            add("flutter", 0, L.T("Drhtanje visine, stariji glas"), 0, 50, 2);
            add("echo", 0, L.T("Jeka, kašnjenje (ms)"), 0, 250, 0);
            add("echo", 1, L.T("Jeka, jačina (posto)"), 0, 100, 0);
            for (int b = 1; b <= 8; b++) add("breath", b - 1, L.F("Šapat (dah), formant {0}", b), 0, 400, 0);
            return p;
        }

        static int Arity(string line)
        {
            switch (line)
            {
                case "pitch": case "consonants": case "echo": return 2;
                case "breath": return 8;
                default: return line.StartsWith("formant") ? 3 : 1;
            }
        }

        public string Path;     // null for a new variant
        readonly List<string> lines = new List<string>();
        readonly Dictionary<string, int[]> values = new Dictionary<string, int[]>();
        readonly Dictionary<string, string> extra = new Dictionary<string, string>();   // formant freqadd and the like
        readonly HashSet<string> present = new HashSet<string>(), touched = new HashSet<string>();
        public bool Changed;

        public static Variant New()
        {
            var v = new Variant();
            v.lines.Add("language variant");
            return v;
        }

        public static Variant Load(string path)
        {
            var v = new Variant { Path = path };
            foreach (string raw in File.ReadAllLines(path, Encoding.Default))
            {
                v.lines.Add(raw);
                string key; string[] nums;
                if (!Parse(raw, out key, out nums)) continue;
                if (v.present.Contains(key)) continue;   // the engine uses the last; keep it simple: first counts
                int n = Arity(key);
                var a = new int[n];
                for (int i = 0; i < n; i++) a[i] = DefaultOf(key, i);
                int got = 0;
                for (int i = 0; i < nums.Length && got < n; i++)
                {
                    int x;
                    if (int.TryParse(nums[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out x)) a[got++] = x; else break;
                }
                if (key.StartsWith("formant") && nums.Length > 3) v.extra[key] = string.Join(" ", nums, 3, nums.Length - 3);
                v.values[key] = a;
                v.present.Add(key);
            }
            return v;
        }

        /// <summary>Recognises an edited line; key is formantN for formants.</summary>
        static bool Parse(string raw, out string key, out string[] nums)
        {
            key = null; nums = null;
            string s = raw;
            int c = s.IndexOf("//");
            if (c >= 0) s = s.Substring(0, c);
            string[] t = s.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (t.Length < 2) return false;
            string k = t[0];
            if (k == "formant")
            {
                int f;
                if (t.Length < 3 || !int.TryParse(t[1], out f) || f < 0 || f > 8) return false;
                key = "formant" + f;
                nums = new string[t.Length - 2];
                Array.Copy(t, 2, nums, 0, nums.Length);
                return true;
            }
            if (k != "pitch" && k != "speed" && k != "voicing" && k != "consonants" && k != "roughness" && k != "flutter" && k != "echo" && k != "breath") return false;
            key = k;
            nums = new string[t.Length - 1];
            Array.Copy(t, 1, nums, 0, nums.Length);
            return true;
        }

        static int DefaultOf(string line, int index)
        {
            foreach (Param p in Params) if (p.Line == line && p.Index == index) return p.Default;
            return 0;
        }

        public int Get(Param p)
        {
            int[] a;
            return values.TryGetValue(p.Line, out a) ? a[p.Index] : p.Default;
        }

        public void Set(Param p, int value)
        {
            int[] a;
            if (!values.TryGetValue(p.Line, out a))
            {
                a = new int[Arity(p.Line)];
                for (int i = 0; i < a.Length; i++) a[i] = DefaultOf(p.Line, i);
                values[p.Line] = a;
            }
            if (a[p.Index] == value) return;
            a[p.Index] = value;
            touched.Add(p.Line);
            Changed = true;
        }

        string Format(string key)
        {
            int[] a = values[key];
            var sb = new StringBuilder();
            if (key.StartsWith("formant")) sb.Append("formant ").Append(key.Substring(7));
            else sb.Append(key);
            foreach (int x in a) sb.Append(' ').Append(x.ToString(CultureInfo.InvariantCulture));
            string e;
            if (extra.TryGetValue(key, out e)) sb.Append(' ').Append(e);
            return sb.ToString();
        }

        /// <summary>The file as text: the original lines with edited values put in, new lines at the end.</summary>
        public string Text(string name)
        {
            var sb = new StringBuilder();
            var done = new HashSet<string>();
            bool hasName = false;
            foreach (string raw in lines)
            {
                string key; string[] nums;
                if (Parse(raw, out key, out nums) && touched.Contains(key) && !done.Contains(key))
                {
                    sb.Append(Format(key)).Append("\r\n");
                    done.Add(key);
                    continue;
                }
                string t = raw.TrimStart();
                if (t.StartsWith("name ") || t == "name")
                {
                    hasName = true;
                    if (name != null) { sb.Append("name ").Append(name).Append("\r\n"); continue; }
                }
                sb.Append(raw).Append("\r\n");
            }
            if (!hasName && name != null) sb.Append("name ").Append(name).Append("\r\n");
            foreach (Param p in Params)
                if (touched.Contains(p.Line) && !done.Contains(p.Line)) { sb.Append(Format(p.Line)).Append("\r\n"); done.Add(p.Line); }
            return sb.ToString();
        }

        /// <summary>The file was written elsewhere (Editor: through a copy as administrator).</summary>
        public void Saved(string path) { Path = path; Changed = false; }

        public void Save(string path, string name)
        {
            File.WriteAllText(path, Text(name), Encoding.Default);
            Path = path;
            Changed = false;
        }
    }
}
