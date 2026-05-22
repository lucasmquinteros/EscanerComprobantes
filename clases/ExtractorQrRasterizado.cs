using clases.interfaces;
using SkiaSharp;

namespace clases
{
    // Renderiza cada página del PDF como imagen de alta resolución y escanea el QR con ZXing.
    // Es el extractor principal para PDFs escaneados físicamente, donde no hay imágenes
    // embebidas separadas. Prueba la página completa y luego cuadrantes inferiores donde
    // AFIP suele ubicar el QR.
    public class ExtractorQrRasterizado : IExtractorQr
    {
        private readonly IRasterizadorPdf _rasterizador;
        private readonly IValidadorQr     _validador;
        private readonly double           _escala;

        public ExtractorQrRasterizado(IRasterizadorPdf rasterizador, IValidadorQr validador, double escala = 3.5)
        {
            _rasterizador = rasterizador;
            _validador    = validador;
            _escala       = escala;
        }

        public string? ExtraerQrUrl(byte[] pdfBytes)
        {
            // Primer pasada a escala estándar (~252 DPI)
            string? found = EscanearAEscala(pdfBytes, _escala, "N2");

            // Si falla, segunda pasada a mayor resolución (~360 DPI).
            // Costosa pero necesaria para QRs pequeños en scans físicos de baja calidad.
            if (found == null && _escala < 5.0)
            {
                Console.WriteLine("  [N2] Reintentando a resolución alta (5.0x ≈ 360 DPI)...");
                found = EscanearAEscala(pdfBytes, 5.0, "N2-hires");
            }

            return found;
        }

        private string? EscanearAEscala(byte[] pdfBytes, double escala, string prefijo)
        {
            var reader    = ImagenUtils.CrearLectorQr();
            string? found = null;

            _rasterizador.ProcesarPaginas(pdfBytes, escala, (bitmap, nroPagina) =>
            {
                if (found != null) return;

                found = ImagenUtils.EscanearQrEnBitmap(reader, bitmap, _validador, $"{prefijo}-pág{nroPagina}-completa");
                if (found != null) return;

                // Cuadrante inferior-derecho (ubicación estándar AFIP en facturas de empresas)
                using var cropDer = ImagenUtils.CropCuadrante(bitmap, Cuadrante.InferiorDerecho);
                found = ImagenUtils.EscanearQrEnBitmap(reader, cropDer, _validador, $"{prefijo}-pág{nroPagina}-inf-der");
                if (found != null) return;

                // Cuadrante inferior-izquierdo (facturas de concesionarias, automotrices, etc.)
                using var cropIzq = ImagenUtils.CropCuadrante(bitmap, Cuadrante.InferiorIzquierdo);
                found = ImagenUtils.EscanearQrEnBitmap(reader, cropIzq, _validador, $"{prefijo}-pág{nroPagina}-inf-izq");

                if (found == null)
                    Console.WriteLine($"    [{prefijo}] Página {nroPagina}: sin QR AFIP válido.");
            });

            return found;
        }
    }
}
