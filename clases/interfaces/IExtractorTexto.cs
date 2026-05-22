namespace clases.interfaces
{
    // Extrae el contenido textual de un PDF como string plano.
    //
    // Dos implementaciones cubren distintos orígenes del PDF:
    //
    //   ExtractorTextoCapa   → usa PdfPig para leer la capa de texto digital del PDF.
    //                          Rápido y exacto. Solo funciona en PDFs nativos (no escaneados).
    //                          En escaneados devuelve null o string vacío.
    //
    //   ExtractorTextoOcr    → rasteriza cada página con IRasterizadorPdf y la procesa con
    //                          Tesseract (modelo spa.traineddata). Funciona en escaneados físicos.
    //                          Más lento y sujeto a errores de reconocimiento.
    //
    // Ambas tienen la misma firma para poder intercambiarse o encadenarse sin cambiar
    // el código del orquestador.
    public interface IExtractorTexto
    {
        // Devuelve el texto completo de todas las páginas del PDF.
        // Devuelve null si no pudo extraer texto (carpeta tessdata ausente, PDF vacío, etc.).
        string? ExtraerTexto(byte[] pdfBytes);
    }
}
