// translate-ui.cs -- translates the settings program's interface (ds9\settings\jezici\en.lang,
// English with the Croatian key) into other languages through Gemini, with the key the author keeps
// in Nemoviz Book Reader (read through its TranslationKeys, as Skladiste\alati\prevoditelj does).
// Checks every answer (same lines, {0} kept, one & where the English has one, no tabs) and then
// moves access keys that collide on one tab or menu to a free letter.
// Build: csc -nologo -platform:x64 -r:System.Web.Extensions.dll -out:translate-ui.exe translate-ui.cs
// Run:   translate-ui.exe <jezici folder> <Book Reader exe> tag=Language name[=cultures] ...
//        (an existing <tag>.lang is skipped; delete it to translate again)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading;

class TranslateUi
{
    const string Endpoint = "https://generativelanguage.googleapis.com/v1beta/models/";
    const string Model = "gemini-3.1-flash-lite";
    static string apiKey;

    const string System1 =
        "You translate the user interface of a small Windows program, \"eSpeak DS9\": the settings of a text-to-speech voice "
      + "used by blind people with screen readers (JAWS, NVDA). Translate from English into {LANG}.\n"
      + "Input lines are: number, TAB, English. Reply with exactly one line per input line: "
      + "number, TAB, translation. Nothing else: no notes, no quotes, no code fences.\n"
      + "Rules:\n"
      + "- Use the words Windows itself uses in {LANG} (OK, Cancel, Apply, File, Open, Save, Save as, Help, About, Exit, Default device).\n"
      + "- Keep {0} exactly as it is.\n"
      + "- If the English has an & (access key), put exactly one & in the translation, directly before a letter or digit of the "
      + "translation. In scripts without suitable letters (Chinese, Japanese, Korean, Indic, Arabic, Ethiopic...) append (&X) at the "
      + "end of the text (before a final colon or ...), with X the Latin letter marked in the English. Without & in the English, use no &.\n"
      + "- Keep a final colon and a final ... when the English has them.\n"
      + "- Do not translate: eSpeak DS9, eSpeak, MP3, WAV, Hz, ms, GNU GPL, Nemoguća vizija, Claude (Anthropic), Jonathan Duddington, "
      + "Formant, Received Pronunciation, West Midlands, Hue, Saigon, Lingua Franca Nova, Lojban.\n"
      + "- Language names: the usual name of that language in {LANG}, as in a list of languages; keep the qualifier in brackets, translated.\n"
      + "- Short and plain. Address the user as Windows does in {LANG}.";

    static int Main(string[] a)
    {
        if (a.Length < 3) { Console.WriteLine("translate-ui <jezici> <Book Reader exe> tag=Name[=cultures] ..."); return 2; }
        string dir = a[0];
        apiKey = Key(a[1], "gemini");
        if (string.IsNullOrEmpty(apiKey)) { Console.WriteLine("nema Gemini kljuca"); return 1; }
        var en = Read(Path.Combine(dir, "en.lang"));
        var hrKeys = en.Keys.ToList();
        int failed = 0;
        for (int i = 2; i < a.Length; i++)
        {
            string[] p = a[i].Split('=');
            string tag = p[0], name = p[1], cultures = p.Length > 2 ? p[2] : tag;
            string outFile = Path.Combine(dir, tag + ".lang");
            Dictionary<string, string> got;
            try
            {
                if (File.Exists(outFile))
                {
                    // An existing file: only the lines still equal to the English go again (the model left
                    // Persian half in English, Hungarian whole sentences). Others keep their translation.
                    got = Read(outFile);
                    var again = hrKeys.Where(k => !got.ContainsKey(k) || (Norm(got[k]) == Norm(en[k]) || Norm(got[k]) == Norm(k)) && en[k] != "{0}" && !en[k].StartsWith("eSpeak")).ToList();
                    if (again.Count == 0) { Console.WriteLine(tag + ": nista za dopunu"); continue; }
                    var fill = Translate(name, again, en, true);
                    int changed = 0;
                    foreach (string k in again) { string old; if (!got.TryGetValue(k, out old) || fill[k] != old) { got[k] = fill[k]; changed++; } }
                    Console.WriteLine(tag + ": dopuna " + changed + " od " + again.Count);
                }
                else got = Translate(name, hrKeys, en, false);
                FixAccessKeys(got, tag);
                var sb = new StringBuilder();
                sb.Append("#culture=").Append(cultures).Append("\n");
                sb.Append("# eSpeak DS9 settings, ").Append(name).Append(". Machine translation (Gemini) from English, ").Append(DateTime.Now.ToString("yyyy-MM-dd")).Append(", not reviewed.\n");
                foreach (string k in hrKeys) sb.Append(k).Append('=').Append(got[k]).Append('\n');
                File.WriteAllText(outFile, sb.ToString(), new UTF8Encoding(false));
                Console.WriteLine(tag + ": " + got.Count + " redaka");
            }
            catch (Exception e) { failed++; Console.WriteLine(tag + ": GRESKA " + e.Message); }
        }
        return failed == 0 ? 0 : 1;
    }

    /// <summary>Text without access keys, so "Languages: (&L)" counts as the English "&Languages:".</summary>
    static string Norm(string s)
    {
        s = System.Text.RegularExpressions.Regex.Replace(s, @"(&.)", "").Replace("&", "");
        return System.Text.RegularExpressions.Regex.Replace(s, @"s+", " ").Trim().ToLowerInvariant();
    }

    static Dictionary<string, string> Read(string file)
    {
        var d = new Dictionary<string, string>();
        foreach (string line in File.ReadAllLines(file, Encoding.UTF8))
        {
            if (line.Length == 0 || line[0] == '#') continue;
            int eq = line.IndexOf('=');
            if (eq > 0) d[line.Substring(0, eq)] = line.Substring(eq + 1);
        }
        return d;
    }

    static Dictionary<string, string> Translate(string lang, List<string> keys, Dictionary<string, string> en, bool second)
    {
        var lines = new List<string>();
        for (int i = 0; i < keys.Count; i++) lines.Add((i + 1) + "\t" + en[keys[i]]);   // no Croatian column: Slovenian, Slovak, Macedonian and Serbian copied it
        for (int attempt = 0; attempt < 3; attempt++)
        {
            string text = Ask(lang, lines, second);
            var got = new Dictionary<string, string>();
            string problem = null;
            foreach (string raw in text.Replace("\r\n", "\n").Split('\n'))
            {
                int tab = raw.IndexOf('\t');
                if (tab <= 0) continue;
                int n;
                if (!int.TryParse(raw.Substring(0, tab).Trim(), out n) || n < 1 || n > keys.Count) continue;
                string v = raw.Substring(tab + 1).Trim();
                int last = v.LastIndexOf('\t');
                if (last >= 0) v = v.Substring(last + 1).Trim();   // an echoed source column
                // Two access keys, one inline and one as (&X) (Amharic, three tries running): keep the (&X).
                if (v.Count(c => c == '&') > 1)
                {
                    int br = v.IndexOf("(&");
                    if (br >= 0) v = v.Substring(0, br).Replace("&", "") + v.Substring(br);
                    else { int first = v.IndexOf('&'); v = v.Substring(0, first + 1) + v.Substring(first + 1).Replace("&", ""); }
                }
                // An & where the English has none (the title About next to the menu item &About): drop it.
                if (en[keys[n - 1]].IndexOf('&') < 0 && v.IndexOf('&') >= 0)
                {
                    int br = v.IndexOf("(&");
                    v = (br >= 0 && br + 4 <= v.Length && v[br + 3] == ')' ? v.Remove(br, 4) : v.Replace("&", "")).Trim();
                }
                got[keys[n - 1]] = v;
            }
            if (got.Count != keys.Count) problem = "vratio " + got.Count + " od " + keys.Count;
            else foreach (string k in keys) { string why = Check(en[k], got[k]); if (why != null) { problem = k + ": " + why; break; } }
            if (problem == null) return got;
            Console.WriteLine("   ponavljam (" + problem + ")");
        }
        throw new Exception("odgovor ne prolazi provjeru ni iz treceg pokusaja");
    }

    static string Check(string src, string got)
    {
        if (got.Length == 0) return "prazno";
        if (src.Contains("{0}") != got.Contains("{0}")) return "{0}";
        int a1 = src.Count(c => c == '&'), a2 = got.Count(c => c == '&');
        if (a1 != a2) return "& " + a1 + " -> " + a2;
        if (a2 == 1)
        {
            int i = got.IndexOf('&');
            if (i + 1 >= got.Length || !char.IsLetterOrDigit(got[i + 1])) return "& bez slova";
        }
        if (got.IndexOf('=') >= 0 && src.IndexOf('=') < 0) return "znak =";
        return null;
    }

    // ---------- access keys: one letter per tab or menu ----------

    // Croatian keys of the controls seen together; the second of a toggled pair (Stop for Start) is left out.
    static readonly string[][] groups =
    {
        new[] { "Po&moć", "&Primijeni", "&Jezici:", "&Varijanta:", "&Dodaj", "&Registrirani glasovi:", "&Ukloni", "&Brzina (posto):", "V&isina:", "&Glasnoća (posto):", "&Automatska promjena jezika", "Provjeravaj &nove inačice" },
        new[] { "Po&moć", "&Primijeni", "&Datoteka", "&Jezik probe:", "&Uređaj za probu:", "&Tekst za probu:", "Čit&aj", "&Bypass (polazna varijanta)", "Pa&rametri:", "&Vrijednost:" },
        new[] { "Po&moć", "&Primijeni", "Otv&ori...", "&Jezik:", "&Varijanta:", "&Brzina (posto):", "V&isina:", "&Glasnoća (posto):", "Pokreni &test", "&Start..." },
        new[] { "&Pomoć", "Š&to je novo", "Provjeri &nove inačice", "&O programu", "&Izlaz" },
        new[] { "&Novo", "&Otvori...", "&Spremi", "Spremi &kao...", "Otvori &tekst za probu..." },
    };

    static char KeyOf(string s)
    {
        int i = s.IndexOf('&');
        return i >= 0 && i + 1 < s.Length ? char.ToLowerInvariant(s[i + 1]) : '\0';
    }

    static void FixAccessKeys(Dictionary<string, string> t, string tag)
    {
        var fixedKeys = new HashSet<string>();   // already settled in an earlier group: may not move
        foreach (string[] g in groups)
        {
            var used = new HashSet<char>();
            foreach (string k in g.Where(fixedKeys.Contains)) used.Add(KeyOf(t[k]));
            foreach (string k in g)
            {
                if (fixedKeys.Contains(k)) continue;
                string v = t[k];
                char c = KeyOf(v);
                if (c != '\0' && !used.Contains(c)) { used.Add(c); fixedKeys.Add(k); continue; }
                string moved = Move(v, used);
                if (moved != null) { Console.WriteLine("   " + tag + ": prečac " + v + " -> " + moved); t[k] = moved; used.Add(KeyOf(moved)); }
                else Console.WriteLine("   " + tag + ": prečac " + v + " ostaje u sudaru");
                fixedKeys.Add(k);
            }
        }
        // the toggled partners take the letter of their pair where they can
        Pair(t, "Čit&aj", "Zaust&avi"); Pair(t, "Pokreni &test", "Zaustavi &test"); Pair(t, "&Start...", "&Stop");
    }

    static void Pair(Dictionary<string, string> t, string a, string b)
    {
        char c = KeyOf(t[a]);
        string v = t[b].Replace("&", "");
        int bracket = t[b].IndexOf("(&");
        if (bracket >= 0) { t[b] = t[b].Substring(0, bracket + 2) + char.ToUpperInvariant(c) + t[b].Substring(bracket + 3); return; }
        int i = v.IndexOf(c.ToString(), StringComparison.OrdinalIgnoreCase);
        if (i >= 0) t[b] = v.Substring(0, i) + "&" + v.Substring(i);
    }

    static string Move(string v, HashSet<char> used)
    {
        int bracket = v.IndexOf("(&");
        if (bracket >= 0)
        {
            for (char c = 'A'; c <= 'Z'; c++)
                if (!used.Contains(char.ToLowerInvariant(c))) return v.Substring(0, bracket + 2) + c + v.Substring(bracket + 3);
            return null;
        }
        string plain = v.Replace("&", "");
        for (int i = 0; i < plain.Length; i++)
            if (char.IsLetterOrDigit(plain[i]) && !used.Contains(char.ToLowerInvariant(plain[i])))
                return plain.Substring(0, i) + "&" + plain.Substring(i);
        return null;
    }

    // ---------- Gemini ----------

    const string Second = "\nThese lines came back in English from an earlier translation. Translate each into {LANG} now. Return the English unchanged ONLY where exactly that word is the normal {LANG} word in Windows (for example OK). Language names are names of languages in {LANG}.";

    static string Ask(string lang, List<string> lines, bool second)
    {
        var sb = new StringBuilder();
        sb.Append("{\"systemInstruction\":{\"parts\":[{\"text\":").Append(JsonStr((System1 + (second ? Second : "")).Replace("{LANG}", lang))).Append("}]},");
        sb.Append("\"contents\":[{\"role\":\"user\",\"parts\":[{\"text\":").Append(JsonStr(string.Join("\n", lines))).Append("}]}],");
        sb.Append("\"generationConfig\":{\"temperature\":0.2,\"maxOutputTokens\":16384}}");
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        byte[] body = Encoding.UTF8.GetBytes(sb.ToString());
        for (int attempt = 1; ; attempt++)
        {
            var req = (HttpWebRequest)WebRequest.Create(Endpoint + Model + ":generateContent");
            req.Method = "POST";
            req.ContentType = "application/json";
            req.Headers["x-goog-api-key"] = apiKey;
            req.Timeout = 180000;
            req.ContentLength = body.Length;
            try
            {
                using (var s = req.GetRequestStream()) s.Write(body, 0, body.Length);
                string json;
                using (var r = (HttpWebResponse)req.GetResponse())
                using (var rd = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) json = rd.ReadToEnd();
                var ser = new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                var d = ser.DeserializeObject(json) as Dictionary<string, object>;
                var cands = d != null && d.ContainsKey("candidates") ? d["candidates"] as object[] : null;
                if (cands == null || cands.Length == 0) throw new Exception("nema odgovora");
                var content = ((Dictionary<string, object>)cands[0])["content"] as Dictionary<string, object>;
                var parts = content["parts"] as object[];
                return (string)((Dictionary<string, object>)parts[0])["text"];
            }
            catch (WebException e)
            {
                var hr = e.Response as HttpWebResponse;
                int code = hr == null ? 0 : (int)hr.StatusCode;
                if ((code == 429 || code == 503 || code == 500 || code == 0) && attempt < 4) { Thread.Sleep(5000 * attempt); continue; }
                throw new Exception("HTTP " + code + " " + e.Message);
            }
        }
    }

    static string JsonStr(string s)
    {
        var sb = new StringBuilder("\"");
        foreach (char c in s)
        {
            if (c == '"') sb.Append("\\\""); else if (c == '\\') sb.Append("\\\\");
            else if (c == '\n') sb.Append("\\n"); else if (c == '\r') sb.Append("\\r"); else if (c == '\t') sb.Append("\\t");
            else if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
            else sb.Append(c);
        }
        return sb.Append('"').ToString();
    }

    static string Key(string exe, string engineId)
    {
        var app = Assembly.LoadFrom(exe);
        Type tk = app.GetTypes().First(x => x.Name == "TranslationKeys");
        return (string)tk.GetMethod("Get", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { engineId });
    }
}
