//StringToBase64XorArrayWithPassphrase
using System;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;

class Program
{
    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.WriteLine("=== String -> (UTF8 -> Base64 -> XOR with SHA256-derived keystream) byte[] generator ===");
        Console.WriteLine("パスフレーズを入力してください。（空にするとランダムシードを自動生成）");
        Console.Write("passphrase> ");
        string? pass = Console.ReadLine();

        byte[] keySeed;
        if (string.IsNullOrEmpty(pass))
        {
            // ランダム生成（よりわかりにくくするオプション）
            keySeed = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(keySeed);
            Console.WriteLine("ランダム seed を生成しました（ソースに埋め込みます）。");
        }
        else
        {
            keySeed = SHA256.HashData(Encoding.UTF8.GetBytes(pass));
            Console.WriteLine("入力パスフレーズから SHA-256 を作成しました（ソースに埋め込みます）。");
        }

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
        Console.WriteLine("using System;");
        Console.WriteLine("using System.Text;");
        Console.WriteLine();
        // 出力: KEY_SEED（SHA-256 の 32 バイト）を埋め込む
        Console.WriteLine("// SHA-256 seed (embedded). Keep this in sync with your Decode function.");
        Console.WriteLine("private static readonly byte[] KEY_SEED = new byte[] {");
        for (int i = 0; i < keySeed.Length; i++)
        {
            Console.Write("    " + keySeed[i]);
            if (i < keySeed.Length - 1) Console.Write(",");
            Console.WriteLine();
        }
        Console.WriteLine("};");
        Console.WriteLine();

        foreach (var it in items)
        {
            // UTF8 -> Base64 -> ASCII bytes -> XOR with keystream (KEY_SEED repeated)
            var utf8 = Encoding.UTF8.GetBytes(it.text);
            var b64 = Convert.ToBase64String(utf8);
            var b64bytes = Encoding.ASCII.GetBytes(b64);
            var xor = new byte[b64bytes.Length];
            for (int i = 0; i < b64bytes.Length; i++)
                xor[i] = (byte)(b64bytes[i] ^ keySeed[i % keySeed.Length]);

            Console.WriteLine($"// \"{EscapeForComment(it.text)}\"  (UTF8 -> Base64 -> XOR with keystream)");
            Console.WriteLine($"byte[] {it.varName} = new byte[] {{ {string.Join(", ", ToNumbers(xor))} }};");
            Console.WriteLine();
        }

        // 復号ヘルパーを出力
        Console.WriteLine("// 復号ヘルパー（XOR with keystream -> Base64 decode -> UTF8）");
        Console.WriteLine("static string DecodeB64XorWithSeed(byte[] data, byte[] keySeed)");
        Console.WriteLine("{");
        Console.WriteLine("    byte[] b64xor = new byte[data.Length];");
        Console.WriteLine("    for (int i = 0; i < data.Length; i++)");
        Console.WriteLine("        b64xor[i] = (byte)(data[i] ^ keySeed[i % keySeed.Length]);");
        Console.WriteLine("    string b64 = Encoding.ASCII.GetString(b64xor);");
        Console.WriteLine("    byte[] utf8 = Convert.FromBase64String(b64);");
        Console.WriteLine("    return Encoding.UTF8.GetString(utf8);");
        Console.WriteLine("}");
        Console.WriteLine();
        Console.WriteLine("// 使い方例:");
        Console.WriteLine("// string q = DecodeB64XorWithSeed(varQuestion1, KEY_SEED);");
        Console.WriteLine("// string a = DecodeB64XorWithSeed(varAnswer1, KEY_SEED);");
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
