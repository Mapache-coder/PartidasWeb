using System.Text;

namespace PartidasWeb.Services;

public static class Codigo128Sat
{
    // Code 128 symbol widths in codeword order. Cross-checked against the ZXing Code128Reader table.
    private static readonly string[] Anchos =
    [
        "212222", "222122", "222221", "121223", "121322", "131222", "122213", "122312", "132212",
        "221213", "221312", "231212", "112232", "122132", "122231", "113222", "123122", "123221",
        "223211", "221132", "221231", "213212", "223112", "312131", "311222", "321122", "321221",
        "312212", "322112", "322211", "212123", "212321", "232121", "111323", "131123", "131321",
        "112313", "132113", "132311", "211313", "231113", "231311", "112133", "112331", "132131",
        "113123", "113321", "133121", "313121", "211331", "231131", "213113", "213311", "213131",
        "311123", "311321", "331121", "312113", "312311", "332111", "314111", "221411", "431111",
        "111224", "111422", "121124", "121421", "141122", "141221", "112214", "112412", "122114",
        "122411", "142112", "142211", "241211", "221114", "413111", "241112", "134111", "111242",
        "121142", "121241", "114212", "124112", "124211", "411212", "421112", "421211", "212141",
        "214121", "412121", "111143", "111341", "131141", "114113", "114311", "411113", "411311",
        "113141", "114131", "311141", "411131", "211412", "211214", "211232", "2331112",
    ];

    public static string Renderizar(string referencia)
    {
        if (PagosSatV2.LimpiarReferencia(referencia) != referencia)
            throw new ArgumentException("Referencia de orden inválida.", nameof(referencia));

        const int inicioC = 105;
        const int silencio = 10;
        var barras = new StringBuilder();
        var x = silencio;
        var checksum = inicioC;
        Dibujar(inicioC);
        for (var i = 0; i < referencia.Length; i += 2)
        {
            var valor = (referencia[i] - '0') * 10 + referencia[i + 1] - '0';
            checksum += valor * (i / 2 + 1);
            Dibujar(valor);
        }
        Dibujar(checksum % 103);
        Dibujar(106);

        return $"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {x + silencio} 60" width="{(x + silencio) * 2}" height="120" shape-rendering="crispEdges"><rect width="100%" height="100%" fill="white"/><g fill="black">{barras}</g></svg>""";

        void Dibujar(int simbolo)
        {
            var anchos = Anchos[simbolo];
            for (var i = 0; i < anchos.Length; i++)
            {
                var ancho = anchos[i] - '0';
                if (i % 2 == 0)
                    barras.Append($"<rect x=\"{x}\" width=\"{ancho}\" height=\"60\"/>");
                x += ancho;
            }
        }
    }
}
