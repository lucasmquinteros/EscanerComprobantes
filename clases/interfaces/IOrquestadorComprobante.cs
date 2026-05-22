namespace clases.interfaces
{
    // Coordina el pipeline completo de extracción de datos de un comprobante AFIP.
    //
    // Pipeline en cascada (cada nivel solo se ejecuta si el anterior no obtuvo resultado):
    //
    //   Nivel 1 — IExtractorQr (nativo):       busca QR en imágenes embebidas del PDF
    //   Nivel 2 — IExtractorQr (rasterizado):  renderiza páginas y escanea QR con ZXing
    //             → si QR encontrado: IDecodificadorQrAfip + IExtractorTexto (capa) para enriquecer
    //   Nivel 3 — IExtractorTexto (OCR):       Tesseract sobre imagen rasterizada
    //             → IParserCampos para extraer campos por Regex
    //
    // El orquestador recibe sus dependencias por constructor (inyección), lo que permite
    // cambiar implementaciones (ej: otro motor OCR, otro lector QR) sin modificar el pipeline.
    public interface IOrquestadorComprobante
    {
        // Procesa el PDF y devuelve el DTO con todos los datos extraíbles.
        // EstadoExtraccion indica el resultado global: "OK", "PARCIAL" o "FALLIDO".
        ComprobanteResponseDto Procesar(byte[] pdfBytes, string nombreArchivo);
    }
}
