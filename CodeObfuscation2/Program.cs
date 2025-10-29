//StringToBase64XorArray
using System;
using System.Text;
using System.Collections.Generic;

class Program
{
    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.WriteLine("=== String -> (UTF8 -> Base64 -> XOR) byte[] generator ===");
        Console.WriteLine("キー（0-255）を入力してください（未入力で 0x5A を使用）:");
        Console.Write("> ");
        string keyLine = Console.ReadLine();
        byte key = 0x5A;
        if (!string.IsNullOrWhiteSpace(keyLine) && byte.TryParse(keyLine.Trim(), out byte parsed))
            key = parsed;

        Console.WriteLine();
        Console.WriteLine("変換したい文字列を1行ずつ入力。空行で終了。");
        Console.WriteLine("変数名を付けたい場合:  varName:あなたの好きな色は？");
        Console.WriteLine();

        var items = new List<(string varName, string text)>();
        int autoIndex = 1;
        while (true)
        {
            Console.Write($"{autoIndex}> ");
            string? line = Console.ReadLine();
            if (line == null || string.IsNullOrWhiteSpace(line)) break;

            string varName, text;
            int sep = line.IndexOf(':');
            if (sep >= 0)
            {
                varName = MakeSafeVarName(line.Substring(0, sep).Trim());
                text = line.Substring(sep + 1);
                if (string.IsNullOrEmpty(varName)) varName = $"var{autoIndex}";
            }
            else
            {
                varName = $"var{autoIndex}";
                text = line;
            }

            items.Add((varName, text));
            autoIndex++;
        }

        if (items.Count == 0)
        {
            Console.WriteLine("入力なし。終了します。");
            return;
        }

        Console.WriteLine();
        Console.WriteLine("// --- 出力（そのままソースへ貼れる形式） ---");
        Console.WriteLine("using System.Text;");
        Console.WriteLine("using System;");
        Console.WriteLine();
        Console.WriteLine("private const byte XOR_KEY = " + key + ";");
        Console.WriteLine();

        foreach (var it in items)
        {
            // 1) UTF8 → 2) Base64 → 3) XOR
            var utf8 = Encoding.UTF8.GetBytes(it.text);
            var b64 = Convert.ToBase64String(utf8);
            var b64bytes = Encoding.ASCII.GetBytes(b64); // Base64はASCII
            var xor = new byte[b64bytes.Length];
            for (int i = 0; i < b64bytes.Length; i++)
                xor[i] = (byte)(b64bytes[i] ^ key);

            Console.WriteLine($"// \"{EscapeForComment(it.text)}\" (UTF8->B64->XOR)");
            Console.WriteLine($"byte[] {it.varName} = new byte[] {{ {string.Join(", ", ToNumbers(xor))} }};");
            Console.WriteLine();
        }

        // 復号ヘルパーも出力
        Console.WriteLine("// 復号ヘルパー： XOR → Base64復号 → UTF-8");
        Console.WriteLine("static string DecodeB64Xor(byte[] data, byte key)");
        Console.WriteLine("{");
        Console.WriteLine("    byte[] b64xor = new byte[data.Length];");
        Console.WriteLine("    for (int i = 0; i < data.Length; i++) b64xor[i] = (byte)(data[i] ^ key);");
        Console.WriteLine("    string b64 = Encoding.ASCII.GetString(b64xor);");
        Console.WriteLine("    byte[] utf8 = Convert.FromBase64String(b64);");
        Console.WriteLine("    return Encoding.UTF8.GetString(utf8);");
        Console.WriteLine("}");
        Console.WriteLine();
        Console.WriteLine("// 例： string question = DecodeB64Xor(var1, XOR_KEY);");
    }

    static IEnumerable<string> ToNumbers(byte[] arr)
    {
        foreach (var b in arr) yield return b.ToString();
    }

    static string MakeSafeVarName(string input)
    {
        if (string.IsNullOrEmpty(input)) return string.Empty;
        var sb = new StringBuilder();
        int i = 0;
        foreach (char c in input)
        {
            if (i == 0)
                sb.Append(char.IsLetter(c) || c == '_' ? c : '_');
            else
                sb.Append(char.IsLetterOrDigit(c) || c == '_' ? c : '_');
            i++;
        }
        var s = sb.ToString();
        if (s.Length > 30) s = s.Substring(0, 30);
        return s;
    }

    static string EscapeForComment(string s)
        => s.Replace("*/", "* /").Replace("\r", "\\r").Replace("\n", "\\n");
}
