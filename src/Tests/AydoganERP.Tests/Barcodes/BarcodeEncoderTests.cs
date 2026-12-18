using System.Text;
using Inventory.Barcodes;

namespace AydoganERP.Tests.Barcodes;

public class BarcodeEncoderTests
{
    [Fact]
    public void Ean13_left_digits_follow_parity_table()
    {
        // 4 = L G L L G G; digits 0 0 6 3 8 1.
        var m = EanEncoder.EncodeEan13("4006381333931");
        Assert.Equal("0001101", m.Substring(3, 7)); // 0 L
        Assert.Equal("0100111", m.Substring(10, 7)); // 0 G
        Assert.Equal("0101111", m.Substring(17, 7)); // 6 L
        Assert.Equal("0111101", m.Substring(24, 7)); // 3 L
        Assert.Equal("0001001", m.Substring(31, 7)); // 8 G
        Assert.Equal("0110011", m.Substring(38, 7)); // 1 G
        // Right half uses R: digit 3 -> 1000010
        Assert.Equal("1000010", m.Substring(50, 7));
    }

    [Fact]
    public void Ean8_and_upca_have_the_standard_module_counts()
    {
        Assert.Equal(67, EanEncoder.EncodeEan8("96385074").Length);
        Assert.Equal(95, EanEncoder.EncodeUpcA("036000291452").Length);
        // UPC-A is EAN-13 with a leading zero.
        Assert.Equal(EanEncoder.EncodeEan13("0036000291452"), EanEncoder.EncodeUpcA("036000291452"));
    }

    [Fact]
    public void Ean_encoders_reject_invalid_values() =>
        Assert.Throws<ArgumentException>(() => EanEncoder.EncodeEan13("4006381333932"));

    [Fact]
    public void Itf14_has_start_and_stop_patterns_and_expected_length()
    {
        var m = ItfEncoder.Encode("15400141288763");
        Assert.StartsWith("1010", m);
        Assert.EndsWith("11101", m);
        // Each digit: 2 wide (3) + 3 narrow (1) = 9 modules.
        Assert.Equal(4 + 14 * 9 + 5, m.Length);
    }

    [Fact]
    public void Code39_every_character_has_three_wide_elements()
    {
        Assert.Equal(44, Code39Encoder.CharacterPatterns.Count);
        Assert.All(Code39Encoder.CharacterPatterns, p => Assert.Equal(3, p.Value.Count(c => c == '1')));
        Assert.Equal(44, Code39Encoder.CharacterPatterns.Values.Distinct().Count());
    }

    [Fact]
    public void Code39_encodes_with_start_stop_and_gaps()
    {
        // Each character is 6 narrow + 3 wide elements = 15 modules; "A" => *A* = 3 characters + 2 gaps.
        var m = Code39Encoder.Encode("A");
        Assert.Equal(3 * 15 + 2, m.Length);
        Assert.StartsWith("100010111011101", m); // '*' = 010010100
    }

    [Fact]
    public void Code128_B_string_has_known_symbol_values()
    {
        // Start B (104), 'A' = 33, checksum (104 + 33*1) % 103 = 34, stop.
        Assert.Equal([104, 33, 34, 106], Code128Encoder.Encode("A"));
    }

    [Fact]
    public void Code128_modules_match_published_widths()
    {
        // Start B 211214, 'A' 111323, checksum 34 = 131123, stop 2331112.
        Assert.Equal("1101001000010100011000100010110001100011101011", Code128Encoder.EncodeModules("A"));
    }

    [Fact]
    public void Code128_uses_set_C_for_digit_runs()
    {
        // Start C (105), 12 (12), 34 (34), checksum (105 + 12*1 + 34*2) % 103 = 82, stop.
        Assert.Equal([105, 12, 34, 82, 106], Code128Encoder.Encode("1234"));
        // Odd run: first digit in B, then switch to C: 104 + 17*1 + 99*2 + 23*3 + 45*4 = 568 % 103 = 53.
        Assert.Equal([104, 17, 99, 23, 45, 53, 106], Code128Encoder.Encode("12345"));
    }

    [Theory]
    [InlineData("Hello, World!")]
    [InlineData("AB1234567890CD")]
    [InlineData("0012")]
    [InlineData("12345")]
    [InlineData("a 1234567 b")]
    [InlineData("SKU00000042")]
    public void Code128_round_trips_through_a_decoder(string value) =>
        Assert.Equal(value, Decode(Code128Encoder.Encode(value)));

    [Fact]
    public void Code128_table_is_self_consistent()
    {
        for (var s = 0; s <= 105; s++)
        {
            var w = Code128Encoder.WidthsOf(s);
            Assert.Equal(11, w.Sum(c => c - '0'));
        }
        Assert.Equal(13, Code128Encoder.WidthsOf(106).Sum(c => c - '0'));
    }

    /// <summary>Reference decoder that also verifies the checksum.</summary>
    private static string Decode(int[] symbols)
    {
        var mode = symbols[0] == Code128Encoder.StartC ? 'C' : 'B';
        var sum = symbols[0];
        var sb = new StringBuilder();
        for (var i = 1; i < symbols.Length - 2; i++)
        {
            var s = symbols[i];
            sum += s * i;
            if (s == Code128Encoder.CodeB) mode = 'B';
            else if (s == Code128Encoder.CodeC) mode = 'C';
            else if (mode == 'C') sb.Append(s.ToString("D2"));
            else sb.Append((char)(s + ' '));
        }
        Assert.Equal(sum % 103, symbols[^2]);
        Assert.Equal(Code128Encoder.Stop, symbols[^1]);
        return sb.ToString();
    }
}
