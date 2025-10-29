//StringToXorArray
using System;
using System.Text;
using System.Collections.Generic;

class Program
{
    static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.WriteLine("=== String -> XOR byte[] generator ===");
        Console.WriteLine("キー（0-255）を入力してください（未入力で 0x5A を使用）:");
        Console.Write("> ");
        string keyLine = Console.ReadLine();
        byte key = 0x5A;
        if (!string.IsNullOrWhiteSpace(keyLine) && byte.TryParse(keyLine.Trim(), out byte parsed))
            key = parsed;

        Console.WriteLine();
        Console.WriteLine("変換したい文字列を入力してください。空行で終了します。");
        Console.WriteLine("同時に変数名を付けたい場合は次のように入力:");
        Console.WriteLine("  varName:あなたの好きな色は？");
        Console.WriteLine("もしくは単に文字列だけを入力すると自動で varN が付きます。");
        Console.WriteLine();

        var items = new List<(string varName, string text)>();
        int autoIndex = 1;
        while (true)
        {
            Console.Write($"{autoIndex}> ");
            string line = Console.ReadLine();
            if (line == null) break;
            if (string.IsNullOrWhiteSpace(line)) break;

            string varName, text;
            if (line.Contains(":"))
            {
                var parts = line.Split(new char[] { ':' }, 2);
                varName = MakeSafeVarName(parts[0].Trim());
                text = parts[1];
                if (string.IsNullOrEmpty(varName))
                    varName = $"var{autoIndex}";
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
        Console.WriteLine();
        Console.WriteLine("private const byte XOR_KEY = " + key + ";");
        Console.WriteLine();

        foreach (var it in items)
        {
            var bytes = Encoding.UTF8.GetBytes(it.text);
            var xorBytes = new List<string>(bytes.Length);
            foreach (var b in bytes)
                xorBytes.Add(((byte)(b ^ key)).ToString());

            Console.WriteLine($"// \"{EscapeForComment(it.text)}\"");
            Console.WriteLine($"byte[] {it.varName} = new byte[] {{ {string.Join(", ", xorBytes)} }};");
            Console.WriteLine();
        }

        // 便利な復号ヘルパーも出力
        Console.WriteLine("// 復号ヘルパー（ランタイムで使う）");
        Console.WriteLine("static string Decode(byte[] data, byte key)");
        Console.WriteLine("{");
        Console.WriteLine("    byte[] buf = new byte[data.Length];");
        Console.WriteLine("    for (int i = 0; i < data.Length; i++) buf[i] = (byte)(data[i] ^ key);");
        Console.WriteLine("    return Encoding.UTF8.GetString(buf);");
        Console.WriteLine("}");
        Console.WriteLine();
        Console.WriteLine("// 使い方例： Console.WriteLine(Decode(var1, XOR_KEY));");
    }

    static string MakeSafeVarName(string input)
    {
        if (string.IsNullOrEmpty(input)) return string.Empty;
        var sb = new StringBuilder();
        // 先頭に数字は入れない
        int i = 0;
        foreach (char c in input)
        {
            if (i == 0)
            {
                if (char.IsLetter(c) || c == '_') sb.Append(c);
                else sb.Append('_');
            }
            else
            {
                if (char.IsLetterOrDigit(c) || c == '_') sb.Append(c);
                else sb.Append('_');
            }
            i++;
        }
        // 短くする（最大30文字）
        var outStr = sb.ToString();
        if (outStr.Length > 30) outStr = outStr.Substring(0, 30);
        return outStr;
    }

    static string EscapeForComment(string s)
    {
        return s.Replace("*/", "* /").Replace("\r", "\\r").Replace("\n", "\\n");
    }
}
