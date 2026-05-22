using clases.interfaces;
using SkiaSharp;
using ZXing.Common;
using ZXing.SkiaSharp;

namespace clases
{
    // Utilidades estáticas de imagen compartidas por los extractores de QR y el OCR.
    // Centraliza operaciones de SkiaSharp y ZXing para evitar duplicación entre clases.
    internal static class ImagenUtils
    {
        internal static BarcodeReader CrearLectorQr() =>
            new BarcodeReader
            {
                Options = new DecodingOptions
                {
                    TryHarder = true,
                    PossibleFormats = new[] { ZXing.BarcodeFormat.QR_CODE }
                }
            };

        // Intenta decodificar un QR en el bitmap dado y valida que sea URL AFIP.
        // Tres intentos en orden creciente de agresividad de preprocesamiento:
        //   1. Imagen original
        //   2. Escala de grises (neutraliza fondos amarillentos o con color)
        //   3. Alto contraste en grises (empuja píxeles a blanco/negro puro — ayuda en scans físicos)
        internal static string? EscanearQrEnBitmap(
            BarcodeReader reader, SKBitmap bitmap, IValidadorQr validador, string contexto = "")
        {
            if (bitmap == null) return null;
            string tag = string.IsNullOrEmpty(contexto) ? "" : $"[{contexto}] ";

            string? Intentar(SKBitmap bmp, string label)
            {
                var r = reader.Decode(bmp);
                if (r == null) { Console.WriteLine($"    {tag}{label}: sin resultado."); return null; }
                if (validador.EsQrAfipValido(r.Text)) { Console.WriteLine($"    {tag}{label}: QR AFIP válido."); return r.Text; }
                string prev = r.Text.Length > 80 ? r.Text[..80] + "…" : r.Text;
                Console.WriteLine($"    {tag}{label}: no es AFIP: \"{prev}\"");
                return null;
            }

            string? found = Intentar(bitmap, "original");
            if (found != null) return found;

            using var gris = ConvertirAGrises(bitmap);
            found = Intentar(gris, "grises");
            if (found != null) return found;

            using var contraste = AplicarAltoContraste(gris);
            return Intentar(contraste, "alto-contraste");
        }

        // Convierte a escala de grises aplicando pesos de luminancia estándar (BT.601).
        // Reduce interferencia de colores del fondo en la detección de módulos del QR.
        internal static SKBitmap ConvertirAGrises(SKBitmap original)
        {
            var salida = new SKBitmap(original.Width, original.Height);
            using var canvas = new SKCanvas(salida);
            using var paint = new SKPaint
            {
                ColorFilter = SKColorFilter.CreateColorMatrix(new float[]
                {
                    0.299f, 0.587f, 0.114f, 0, 0,
                    0.299f, 0.587f, 0.114f, 0, 0,
                    0.299f, 0.587f, 0.114f, 0, 0,
                    0,      0,      0,      1, 0
                })
            };
            canvas.DrawBitmap(original, 0, 0, paint);
            return salida;
        }

        // Aplica contraste extremo sobre una imagen en grises para simular binarización.
        // Factor k=3: píxeles oscuros → negro puro, píxeles claros → blanco puro.
        // Mejora la detección del QR en scans físicos con ruido o fondo sucio.
        internal static SKBitmap AplicarAltoContraste(SKBitmap gris)
        {
            const float k = 3f; // factor de contraste; >1 amplifica diferencias
            var salida = new SKBitmap(gris.Width, gris.Height);
            using var canvas = new SKCanvas(salida);
            using var paint = new SKPaint
            {
                ColorFilter = SKColorFilter.CreateColorMatrix(new float[]
                {
                    k, 0, 0, 0, -(k - 1) / 2f,
                    0, k, 0, 0, -(k - 1) / 2f,
                    0, 0, k, 0, -(k - 1) / 2f,
                    0, 0, 0, 1, 0
                })
            };
            canvas.DrawBitmap(gris, 0, 0, paint);
            return salida;
        }

        // Recorta el tercio inferior del bitmap dividido a la mitad horizontalmente.
        // Aislar la zona del QR reduce el ruido visual del resto de la factura.
        internal static SKBitmap CropCuadrante(SKBitmap bitmap, Cuadrante cuadrante)
        {
            int mitadAncho = bitmap.Width / 2;
            int inicioY    = bitmap.Height * 2 / 3;

            var src = cuadrante == Cuadrante.InferiorDerecho
                ? new SKRectI(mitadAncho, inicioY, bitmap.Width, bitmap.Height)
                : new SKRectI(0,          inicioY, mitadAncho,  bitmap.Height);

            var crop = new SKBitmap(src.Width, src.Height);
            using var canvas = new SKCanvas(crop);
            canvas.DrawBitmap(bitmap, src, new SKRect(0, 0, src.Width, src.Height));
            return crop;
        }
    }
}
