using System.Text;
using Inventory.Barcodes.Enums;

namespace Inventory.Barcodes;

// Each encoder returns the symbol as a string of modules: '1' = bar, '0' = space, one char per narrow module.

/// <summary>EAN-13, EAN-8 and UPC-A bar patterns.</summary>
public static class EanEncoder
{
    private const string Guard = "101";
    private const string Centre = "01010";

    private static readonly string[] L =
    [
        "0001101", "0011001", "0010011", "0111101", "0100011", "0110001", "0101111", "0111011", "0110111", "0001011",
    ];

    private static readonly string[] G = L.Select(p => new string(Reverse(Complement(p)))).ToArray();
    private static readonly string[] R = L.Select(Complement).ToArray();

    private static readonly string[] Parity =
    [
        "LLLLLL", "LLGLGG", "LLGGLG", "LLGGGL", "LGLLGG", "LGGLLG", "LGGGLL", "LGLGLG", "LGLGGL", "LGGLGL",
    ];

    public static string EncodeEan13(string value)
    {
        Require(BarcodeType.Ean13, value);
        var parity = Parity[value[0] - '0'];
        var sb = new StringBuilder(95).Append(Guard);
        for (var i = 0; i < 6; i++)
            sb.Append(parity[i] == 'L' ? L[value[i + 1] - '0'] : G[value[i + 1] - '0']);
        sb.Append(Centre);
        for (var i = 7; i < 13; i++)
            sb.Append(R[value[i] - '0']);
        return sb.Append(Guard).ToString();
    }

    public static string EncodeEan8(string value)
    {
        Require(BarcodeType.Ean8, value);
        var sb = new StringBuilder(67).Append(Guard);
        for (var i = 0; i < 4; i++)
            sb.Append(L[value[i] - '0']);
        sb.Append(Centre);
        for (var i = 4; i < 8; i++)
            sb.Append(R[value[i] - '0']);
        return sb.Append(Guard).ToString();
    }

    /// <summary>UPC-A is an EAN-13 with a leading zero: the number system digit is encoded in the left half with L patterns.</summary>
    public static string EncodeUpcA(string value)
    {
        Require(BarcodeType.UpcA, value);
        return EncodeEan13("0" + value);
    }

    private static void Require(BarcodeType type, string value)
    {
        var result = BarcodeRules.Validate(type, value);
        if (!result.IsValid)
            throw new ArgumentException(result.Message, nameof(value));
    }

    private static string Complement(string p) => new(p.Select(c => c == '0' ? '1' : '0').ToArray());

    private static char[] Reverse(string p)
    {
        var a = p.ToCharArray();
        Array.Reverse(a);
        return a;
    }
}

/// <summary>Interleaved 2 of 5 (used for ITF-14 carton codes).</summary>
public static class ItfEncoder
{
    // n = narrow, w = wide; five elements per digit.
    private static readonly string[] Patterns = ["nnwwn", "wnnnw", "nwnnw", "wwnnn", "nnwnw", "wnwnn", "nwwnn", "nnnww", "wnnwn", "nwnwn"];

    private const int Wide = 3;

    /// <summary>Encodes an even-length digit string (start + interleaved pairs + stop).</summary>
    public static string Encode(string digits)
    {
        if (string.IsNullOrEmpty(digits) || digits.Length % 2 != 0 || !digits.All(c => c is >= '0' and <= '9'))
            throw new ArgumentException("ITF needs an even number of digits.", nameof(digits));

        var sb = new StringBuilder("1010"); // start: narrow bar, narrow space, narrow bar, narrow space
        for (var i = 0; i < digits.Length; i += 2)
        {
            var bars = Patterns[digits[i] - '0'];
            var spaces = Patterns[digits[i + 1] - '0'];
            for (var k = 0; k < 5; k++)
            {
                sb.Append('1', bars[k] == 'w' ? Wide : 1);
                sb.Append('0', spaces[k] == 'w' ? Wide : 1);
            }
        }
        return sb.Append("11101").ToString(); // stop: wide bar, narrow space, narrow bar
    }
}

/// <summary>Code 39 (full-ASCII extensions are not supported; the plain 43-character set only).</summary>
public static class Code39Encoder
{
    // Nine elements per character, bar first, alternating bar/space; '1' marks a wide element.
    private static readonly Dictionary<char, string> Patterns = new()
    {
        ['0'] = "000110100", ['1'] = "100100001", ['2'] = "001100001", ['3'] = "101100000", ['4'] = "000110001",
        ['5'] = "100110000", ['6'] = "001110000", ['7'] = "000100101", ['8'] = "100100100", ['9'] = "001100100",
        ['A'] = "100001001", ['B'] = "001001001", ['C'] = "101001000", ['D'] = "000011001", ['E'] = "100011000",
        ['F'] = "001011000", ['G'] = "000001101", ['H'] = "100001100", ['I'] = "001001100", ['J'] = "000011100",
        ['K'] = "100000011", ['L'] = "001000011", ['M'] = "101000010", ['N'] = "000010011", ['O'] = "100010010",
        ['P'] = "001010010", ['Q'] = "000000111", ['R'] = "100000110", ['S'] = "001000110", ['T'] = "000010110",
        ['U'] = "110000001", ['V'] = "011000001", ['W'] = "111000000", ['X'] = "010010001", ['Y'] = "110010000",
        ['Z'] = "011010000", ['-'] = "010000101", ['.'] = "110000100", [' '] = "011000100", ['$'] = "010101000",
        ['/'] = "010100010", ['+'] = "010001010", ['%'] = "000101010", ['*'] = "010010100",
    };

    private const int Wide = 3;

    public static IReadOnlyDictionary<char, string> CharacterPatterns => Patterns;

    public static string Encode(string value)
    {
        var result = BarcodeRules.Validate(BarcodeType.Code39, value);
        if (!result.IsValid)
            throw new ArgumentException(result.Message, nameof(value));

        var sb = new StringBuilder();
        foreach (var c in "*" + value + "*")
        {
            if (sb.Length > 0)
                sb.Append('0'); // narrow inter-character gap
            var pattern = Patterns[c];
            for (var k = 0; k < 9; k++)
                sb.Append(k % 2 == 0 ? '1' : '0', pattern[k] == '1' ? Wide : 1);
        }
        return sb.ToString();
    }
}
