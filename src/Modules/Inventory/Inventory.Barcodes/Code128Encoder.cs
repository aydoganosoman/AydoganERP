using System.Text;
using Inventory.Barcodes.Enums;

namespace Inventory.Barcodes;

/// <summary>Code 128 encoder using code sets B and C (printable ASCII, with digit pairs packed in set C).</summary>
public static class Code128Encoder
{
    public const int StartB = 104;
    public const int StartC = 105;
    public const int CodeB = 100;
    public const int CodeC = 99;
    public const int Stop = 106;

    // Element widths (bar, space, bar, space, bar, space) for symbol values 0-105; the stop symbol has seven elements.
    private static readonly string[] Widths =
    [
        "212222", "222122", "222221", "121223", "121322", "131222", "122213", "122312", "132212", "221213",
        "221312", "231212", "112232", "122132", "122231", "113222", "123122", "123221", "223211", "221132",
        "221231", "213212", "223112", "312131", "311222", "321122", "321221", "312212", "322112", "322211",
        "212123", "212321", "232121", "111323", "131123", "131321", "112313", "132113", "132311", "211313",
        "231113", "231311", "112133", "112331", "132131", "113123", "113321", "133121", "313121", "211331",
        "231131", "213113", "213311", "213131", "311123", "311321", "331121", "312113", "312311", "332111",
        "314111", "221411", "431111", "111224", "111422", "121124", "121421", "141122", "141221", "112214",
        "112412", "122114", "122411", "142112", "142211", "241211", "221114", "413111", "241112", "134111",
        "111242", "121142", "121241", "114212", "124112", "124211", "411212", "421112", "421211", "212141",
        "214121", "412121", "111143", "111341", "131141", "114113", "114311", "411113", "411311", "113141",
        "114131", "311141", "411131", "211412", "211214", "211232", "2331112",
    ];

    public static string WidthsOf(int symbol) => Widths[symbol];

    /// <summary>Symbol values for a string: start code, data, checksum and stop.</summary>
    public static int[] Encode(string value)
    {
        var result = BarcodeRules.Validate(BarcodeType.Code128, value);
        if (!result.IsValid)
            throw new ArgumentException(result.Message, nameof(value));

        var codes = new List<int>();
        var inC = false;
        var i = 0;
        while (i < value.Length)
        {
            var run = DigitRun(value, i);
            // Digit pairs are worth packing when they open the symbol (4+) or in the middle (6+).
            var packable = run >= (i == 0 ? 4 : 6);

            if (packable)
            {
                if (run % 2 == 1)
                {
                    // Odd run: the first digit goes in set B, the rest in pairs in set C.
                    if (codes.Count == 0)
                        codes.Add(StartB);
                    else if (inC)
                        codes.Add(CodeB);
                    codes.Add(value[i] - ' ');
                    inC = false;
                    i++;
                    run--;
                }
                if (!inC)
                {
                    codes.Add(codes.Count == 0 ? StartC : CodeC);
                    inC = true;
                }
                for (var k = 0; k < run; k += 2)
                    codes.Add((value[i + k] - '0') * 10 + (value[i + k + 1] - '0'));
                i += run;
            }
            else
            {
                if (codes.Count == 0)
                    codes.Add(StartB);
                else if (inC)
                    codes.Add(CodeB);
                inC = false;
                codes.Add(value[i] - ' ');
                i++;
            }
        }

        var checksum = codes[0];
        for (var p = 1; p < codes.Count; p++)
            checksum += codes[p] * p;
        codes.Add(checksum % 103);
        codes.Add(Stop);
        return codes.ToArray();
    }

    /// <summary>Module string ('1' bar, '0' space) for a string.</summary>
    public static string EncodeModules(string value) => ToModules(Encode(value));

    public static string ToModules(IEnumerable<int> symbols)
    {
        var sb = new StringBuilder();
        foreach (var symbol in symbols)
        {
            var bar = true;
            foreach (var w in Widths[symbol])
            {
                sb.Append(bar ? '1' : '0', w - '0');
                bar = !bar;
            }
        }
        return sb.ToString();
    }

    private static int DigitRun(string value, int from)
    {
        var n = 0;
        while (from + n < value.Length && value[from + n] is >= '0' and <= '9')
            n++;
        return n;
    }
}
