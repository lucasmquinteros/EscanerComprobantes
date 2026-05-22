using clases.interfaces;
using SkiaSharp;
using System.Text;
using Tesseract;

namespace clases
{
    // Extrae texto de PDFs escaneados usando Tesseract OCR sobre páginas rasterizadas.
    // Requiere .\tessdata\spa.traineddata — ver README para descarga.
    // Más lento y aproximado que ExtractorTextoCapaDigital; se usa solo cuando no hay QR
    // ni capa de texto digital.
    public class ExtractorTextoOcr : IExtractorTexto
    {
        private readonly IRasterizadorPdf _rasterizador;
        private readonly string           _tessdataPath;
        private readonly double           _escala;

        public ExtractorTextoOcr(IRasterizadorPdf rasterizador, string tessdataPath = @".\tessdata", double escala = 3.5)
        {
            _rasterizador = rasterizador;
            _tessdataPath = tessdataPath;
            _escala       = escala;
        }

        public string? ExtraerTexto(byte[] pdfBytes)
        {
            if (!Directory.Exists(_tessdataPath))
            {
                Console.WriteLine($"  [OCR] Carpeta tessdata no encontrada en '{Path.GetFullPath(_tessdataPath)}'.");
                Console.WriteLine("  [OCR] Ver README — sección Requisitos — para descargar spa.traineddata.");
                return null;
            }

            var sb = new StringBuilder();
            try
            {
                using var engine = new TesseractEngine(_tessdataPath, "spa", EngineMode.Default);

                _rasterizador.ProcesarPaginas(pdfBytes, _escala, (bitmap, nroPagina) =>
                {
                    Console.WriteLine($"  [OCR] Procesando página {nroPagina}...");

                    // Convertimos a PNG en memoria porque Tesseract necesita un formato de imagen estándar,
                    // no los bytes BGRA crudos que devuelve Docnet.
                    using var ms = new MemoryStream();
                    bitmap.Encode(ms, SKEncodedImageFormat.Png, 100);

                    using var pix  = Pix.LoadFromMemory(ms.ToArray());
                    using var page = engine.Process(pix);
                    string textoPagina = page.GetText();
                    Console.WriteLine($"  [OCR] Página {nroPagina}: {textoPagina.Length} caracteres.");
                    sb.AppendLine(textoPagina);
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  [OCR] Error: {ex.Message}");
            }

            string total = sb.ToString().Trim();
            return total.Length > 0 ? total : null;
        }
    }
}
