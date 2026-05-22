using clases.interfaces;
using System.Text;
using UglyToad.PdfPig;

namespace clases
{
    // Extrae el texto de la capa digital del PDF usando PdfPig.
    // Rápido y exacto, pero solo funciona en PDFs creados digitalmente (no escaneados).
    // En PDFs escaneados devuelve null o string vacío sin lanzar excepciones.
    public class ExtractorTextoCapaDigital : IExtractorTexto
    {
        public string? ExtraerTexto(byte[] pdfBytes)
        {
            try
            {
                using var document = PdfDocument.Open(pdfBytes);
                var sb = new StringBuilder();
                foreach (var page in document.GetPages())
                    sb.Append(page.Text).Append(' ');

                string texto = sb.ToString().Trim();
                if (texto.Length == 0)
                {
                    Console.WriteLine("  [TextoPlano] El PDF no tiene capa de texto digital (probable escaneado).");
                    return null;
                }

                Console.WriteLine($"  [TextoPlano] {texto.Length} caracteres extraídos de la capa digital.");
                return texto;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  [TextoPlano] Error: {ex.Message}");
                return null;
            }
        }
    }
}
