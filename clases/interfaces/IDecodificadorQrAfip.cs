namespace clases.interfaces
{
    // Decodifica el payload Base64 contenido en la URL del QR de AFIP y lo mapea al DTO.
    //
    // Responsabilidades:
    //   1. Extraer el fragmento Base64 de la URL (parte después de "?p=")
    //   2. Limpiar caracteres inválidos que ZXing puede introducir si no leyó el QR completo
    //   3. Deserializar el JSON resultante al modelo AfipQrPayload
    //   4. Mapear los campos del payload al ComprobanteResponseDto con confianza 1.0
    //
    // Los campos que el QR de AFIP NO incluye (razón social, IVA, percepciones) quedan en null
    // para que las etapas posteriores (texto plano u OCR) los completen con menor confianza.
    public interface IDecodificadorQrAfip
    {
        // Recibe la URL completa del QR validada por IValidadorQr.
        // Devuelve el DTO con los campos del QR poblados y el resto en null.
        // Si el payload está corrupto o truncado, EstadoExtraccion = "ERROR".
        ComprobanteResponseDto Decodificar(string qrUrl, string nombreArchivo);
    }
}
