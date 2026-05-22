using SkiaSharp;

namespace clases.interfaces
{
    // Convierte páginas de un PDF en imágenes de mapa de bits listas para ser procesadas.
    //
    // Centraliza la lógica de Docnet (resolución, formato de píxeles BGRA, gestión de memoria
    // con GCHandle) para que los extractores de QR y el OCR no la dupliquen.
    // El parámetro `escala` se aplica sobre los 72 DPI base del estándar PDF:
    //   escala 3.5 → ~252 DPI, escala 4.0 → ~288 DPI, etc.
    public interface IRasterizadorPdf
    {
        // Rasteriza todas las páginas del PDF e invoca procesarPagina por cada una.
        // El bitmap se construye dentro del callback y se libera a
        // l salir — no guardar referencias externas.
        // El segundo parametro del action es el numero de pagina, base 1 (primera página = 1).
        void ProcesarPaginas(byte[] pdfBytes, double escala, Action<SKBitmap, int> procesarPagina);
    }
}
