namespace clases.interfaces
{
    // Estrategia para localizar el QR de AFIP dentro de un PDF.
    //
    // El sistema usa este contrato para implementar distintas estrategias según el origen del PDF:
    //   - Extracción nativa:    busca objetos imagen ya embebidos en el PDF (PDFs digitales)
    //   - Extracción rasterizada: renderiza cada página como imagen y la escanea con ZXing (escaneados físicos)
    //
    // Ambas implementaciones devuelven el mismo tipo, lo que permite encadenarlas en cascada
    // sin que el orquestador sepa cuál de las dos tuvo éxito.
    public interface IExtractorQr
    {
        // Intenta localizar y leer el QR de AFIP en el PDF dado.
        // Devuelve la URL completa del QR (ej: "http://www.afip.gob.ar/fe/qr/?p=...") si la encuentra.
        // Devuelve null si no detecta ningún QR válido en ninguna página.
        string? ExtraerQrUrl(byte[] pdfBytes);
    }
}
