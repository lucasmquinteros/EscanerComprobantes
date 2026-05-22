namespace clases.interfaces
{
    // Verifica que el texto decodificado por ZXing sea efectivamente un QR de AFIP.
    //
    // ZXing puede devolver falsos positivos: lee patrones regulares de la imagen (tramas,
    // bordes de tabla, etc.) como si fueran QR y devuelve texto basura. Sin esta validación
    // ese texto basura se intenta decodificar como payload AFIP y falla silenciosamente.
    public interface IValidadorQr
    {
        // Devuelve true si el texto corresponde a una URL AFIP válida.
        // Una URL válida comienza con "http://www.afip.gob.ar/fe/qr/?p=" o la variante https.
        bool EsQrAfipValido(string textoDecodificado);
    }
}
