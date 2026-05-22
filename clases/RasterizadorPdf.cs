using clases.interfaces;
using Docnet.Core;
using Docnet.Core.Models;
using SkiaSharp;
using System.Runtime.InteropServices;

namespace clases
{
    public class RasterizadorPdf : IRasterizadorPdf
    {
        // Rasteriza cada página e invoca el callback con el SKBitmap resultante.
        // El bitmap apunta a memoria pinada que se libera al terminar el callback —
        // no guardar referencias externas al SKBitmap fuera del Action.
        public void ProcesarPaginas(byte[] pdfBytes, double escala, Action<SKBitmap, int> procesarPagina)
        {
            using var library   = DocLib.Instance;
            using var docReader = library.GetDocReader(pdfBytes, new PageDimensions(escala));
            int total = docReader.GetPageCount();

            for (int i = 0; i < total; i++)
            {
                using var pageReader = docReader.GetPageReader(i);

                var rawBytes = pageReader.GetImage();
                int width    = pageReader.GetPageWidth();
                int height   = pageReader.GetPageHeight();

                Console.WriteLine($"    [Raster] Página {i + 1}/{total}: {width}x{height} px ({escala}x ≈ {(int)(72 * escala)} DPI)");

                var info = new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
                using var bitmap = new SKBitmap();
                var handle = GCHandle.Alloc(rawBytes, GCHandleType.Pinned);
                try
                {
                    bitmap.InstallPixels(info, handle.AddrOfPinnedObject(), info.RowBytes, null);
                    procesarPagina(bitmap, i + 1);
                }
                finally
                {
                    handle.Free();
                }
            }
        }
    }
}
