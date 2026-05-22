using clases.interfaces;
using SkiaSharp;
using UglyToad.PdfPig;

namespace clases
{
    // Busca el QR en objetos imagen ya embebidos dentro del PDF.
    // Funciona en PDFs digitales donde el QR fue inserado como imagen separada.
    // En PDFs escaneados la página entera ES una imagen (sin header estándar decodificable),
    // por lo que este extractor devuelve null y el orquestador pasa al ExtractorQrRasterizado.
    public class ExtractorQrNativo : IExtractorQr
    {
        private readonly IValidadorQr _validador;

        public ExtractorQrNativo(IValidadorQr validador) => _validador = validador;

        public string? ExtraerQrUrl(byte[] pdfBytes)
        {
            var reader = ImagenUtils.CrearLectorQr();
            using var document = PdfDocument.Open(pdfBytes);

            foreach (var page in document.GetPages())
            {
                var images = page.GetImages().ToList();
                Console.WriteLine($"  [N1] Página {page.Number}: {images.Count} imagen(es) embebida(s).");

                int idx = 0;
                foreach (var img in images)
                {
                    idx++;
                    try
                    {
                        using var bitmap = SKBitmap.Decode(img.RawBytes.ToArray());
                        if (bitmap == null)
                        {
                            Console.WriteLine($"    [N1] Imagen {idx}: sin header estándar — el Nivel 2 la cubre.");
                            continue;
                        }

                        Console.WriteLine($"    [N1] Imagen {idx}: {bitmap.Width}x{bitmap.Height} px — escaneando QR...");
                        string? result = ImagenUtils.EscanearQrEnBitmap(reader, bitmap, _validador, $"N1-pág{page.Number}-img{idx}");
                        if (result != null) return result;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"    [N1] Imagen {idx}: excepción — {ex.Message}");
                    }
                }
            }
            return null;
        }
    }
}
