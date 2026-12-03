using System.Xml.Linq;
using PartidasWeb.Services;
using Xunit;

namespace PartidasWeb.Tests;

public sealed class SatBarcodeTests
{
    [Fact]
    public void BarcodeMatchesIndependentCode128CReferenceVector()
    {
        // Code C vector for 00 11 22 33 44 55 66 77 88 99 00 01, checksum 39.
        var expected = ("211232 212222 231212 223112 111323 132131 311321 121421 " +
            "413111 421211 113141 212222 222122 211313 2331112").Replace(" ", "");
        var svg = XDocument.Parse(Codigo128Sat.Renderizar("001122334455667788990001")).Root!;
        var ns = svg.Name.Namespace;
        var bars = svg.Element(ns + "g")!.Elements(ns + "rect").ToArray();
        var measured = new List<int>();
        var cursor = 10;
        foreach (var bar in bars)
        {
            var x = (int)bar.Attribute("x")!;
            if (x > cursor)
                measured.Add(x - cursor);
            var width = (int)bar.Attribute("width")!;
            measured.Add(width);
            cursor = x + width;
        }
        Assert.Equal(expected, string.Concat(measured));
        Assert.Equal($"0 0 {cursor + 10} 60", (string)svg.Attribute("viewBox")!);
        Assert.Throws<ArgumentException>(() => Codigo128Sat.Renderizar("REF-INVALIDA"));
    }
}
