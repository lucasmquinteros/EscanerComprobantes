using clases.interfaces;

namespace clases
{
    // Coordina el pipeline completo de extracción en tres niveles en cascada.
    // Cada nivel solo se ejecuta si el anterior no obtuvo resultado.
    //
    //   N1 — ExtractorQrNativo:       objetos imagen embebidos en el PDF
    //   N2 — ExtractorQrRasterizado:  renderizado de página + ZXing
    //        → si QR: DecodificadorQrAfip + ExtractorTextoCapaDigital + ParserCampos
    //   N3 — ExtractorTextoOcr:       Tesseract sobre imagen rasterizada + ParserCampos
    public class OrquestadorComprobante : IOrquestadorComprobante
    {
        private readonly IExtractorQr        _extractorNativo;
        private readonly IExtractorQr        _extractorRasterizado;
        private readonly IDecodificadorQrAfip _decodificador;
        private readonly IExtractorTexto     _extractorTextoPlano;
        private readonly IExtractorTexto     _extractorOcr;
        private readonly IParserCampos       _parser;

        public OrquestadorComprobante(
            IExtractorQr         extractorNativo,
            IExtractorQr         extractorRasterizado,
            IDecodificadorQrAfip decodificador,
            IExtractorTexto      extractorTextoPlano,
            IExtractorTexto      extractorOcr,
            IParserCampos        parser)
        {
            _extractorNativo      = extractorNativo;
            _extractorRasterizado = extractorRasterizado;
            _decodificador        = decodificador;
            _extractorTextoPlano  = extractorTextoPlano;
            _extractorOcr         = extractorOcr;
            _parser               = parser;
        }

        public ComprobanteResponseDto Procesar(byte[] pdfBytes, string nombreArchivo)
        {
            var response = new ComprobanteResponseDto { ArchivoOriginal = nombreArchivo };

            // ── Nivel 1: imágenes nativas embebidas ───────────────────────────────────
            Console.WriteLine("\n[Fase 1] Buscando QR en imágenes nativas del PDF...");
            string? qrUrl = _extractorNativo.ExtraerQrUrl(pdfBytes);

            // ── Nivel 2: rasterización de página completa ─────────────────────────────
            if (qrUrl == null)
            {
                Console.WriteLine("\n[Fase 2] Rasterizando páginas para buscar QR...");
                qrUrl = _extractorRasterizado.ExtraerQrUrl(pdfBytes);
            }

            if (qrUrl != null)
            {
                Console.WriteLine("\n¡QR encontrado! Decodificando datos oficiales...");
                response = _decodificador.Decodificar(qrUrl, nombreArchivo);

                // Enriquecemos con campos que el QR no trae (razón social, IVA, etc.)
                Console.WriteLine("Buscando capa de texto para completar campos faltantes...");
                string? textoPlano = _extractorTextoPlano.ExtraerTexto(pdfBytes);
                if (textoPlano != null)
                {
                    response.Fuente.TieneCapaTexto = true;
                    _parser.LlenarCampos(textoPlano, response);
                }
            }
            else
            {
                // ── Nivel 3: OCR con Tesseract ────────────────────────────────────────
                Console.WriteLine("\n[Fase 3] QR no encontrado. Iniciando OCR con Tesseract...");
                response.Fuente.RequirioOCR = true;

                string? textoOcr = _extractorOcr.ExtraerTexto(pdfBytes);
                if (textoOcr != null)
                    _parser.LlenarCampos(textoOcr, response);
                else
                    response.EstadoExtraccion = EstadoExtraccion.FALLIDO.ToString();
            }

            return response;
        }
    }
}
