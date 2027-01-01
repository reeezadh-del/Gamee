using System.Collections.Generic;
using System.Text;

// Unity IMGUI does not shape or reorder Persian, so we do it here.
public static class Persian
{
    // letter -> first presentation form (isolated), number of forms (2 = right-joining only)
    static readonly Dictionary<char, int[]> Forms = new Dictionary<char, int[]>
    {
        {'آ', new[]{0xFE81,2}}, {'ا', new[]{0xFE8D,2}}, {'ب', new[]{0xFE8F,4}}, {'پ', new[]{0xFB56,4}},
        {'ت', new[]{0xFE95,4}}, {'ث', new[]{0xFE99,4}}, {'ج', new[]{0xFE9D,4}}, {'چ', new[]{0xFB7A,4}},
        {'ح', new[]{0xFEA1,4}}, {'خ', new[]{0xFEA5,4}}, {'د', new[]{0xFEA9,2}}, {'ذ', new[]{0xFEAB,2}},
        {'ر', new[]{0xFEAD,2}}, {'ز', new[]{0xFEAF,2}}, {'ژ', new[]{0xFB8A,2}}, {'س', new[]{0xFEB1,4}},
        {'ش', new[]{0xFEB5,4}}, {'ص', new[]{0xFEB9,4}}, {'ض', new[]{0xFEBD,4}}, {'ط', new[]{0xFEC1,4}},
        {'ظ', new[]{0xFEC5,4}}, {'ع', new[]{0xFEC9,4}}, {'غ', new[]{0xFECD,4}}, {'ف', new[]{0xFED1,4}},
        {'ق', new[]{0xFED5,4}}, {'ک', new[]{0xFB8E,4}}, {'گ', new[]{0xFB92,4}}, {'ل', new[]{0xFEDD,4}},
        {'م', new[]{0xFEE1,4}}, {'ن', new[]{0xFEE5,4}}, {'و', new[]{0xFEED,2}}, {'ه', new[]{0xFEE9,4}},
        {'ی', new[]{0xFBFC,4}}
    };

    public static string Fix(string s)
    {
        s = s.Replace("\u0644\u0627", "\uE000");   // lam + alef is one shape
        var shaped = new char[s.Length];
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] == '\uE000')
            {
                int[] before;
                bool joined = i > 0 && Forms.TryGetValue(s[i - 1], out before) && before[1] == 4;
                shaped[i] = joined ? '\uFEFC' : '\uFEFB';
                continue;
            }
            int[] f;
            if (!Forms.TryGetValue(s[i], out f)) { shaped[i] = s[i]; continue; }
            int[] prev = null;
            bool joinPrev = i > 0 && Forms.TryGetValue(s[i - 1], out prev) && prev[1] == 4;
            bool joinNext = f[1] == 4 && i + 1 < s.Length && (Forms.ContainsKey(s[i + 1]) || s[i + 1] == '\uE000');
            int form = joinPrev ? (joinNext ? 3 : 1) : (joinNext ? 2 : 0);
            shaped[i] = (char)(f[0] + form);
        }
        // reverse for right-to-left, keeping numbers readable
        var result = new StringBuilder();
        for (int i = shaped.Length - 1; i >= 0; i--)
        {
            if (!char.IsDigit(shaped[i])) { result.Append(shaped[i]); continue; }
            int end = i;
            while (i > 0 && char.IsDigit(shaped[i - 1])) i--;
            result.Append(shaped, i, end - i + 1);
        }
        return result.ToString();
    }
}
