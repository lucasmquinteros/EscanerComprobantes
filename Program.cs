using clases;
using clases.interfaces;
using System.Text.Json;
using System.Text.Json.Serialization;

class Program
{
    private const string DIRECTORIO   = @"C:\AutopackWeb\Facturas";
    private const double ESCALA       = 3.5;
    private const string TESSDATA     = @".\tessdata";

    static void Main(string[] args)
    {
        // Composición de dependencias — cada interfaz tiene una implementación concreta.
        // Para cambiar comportamiento (otro OCR, otra resolución) solo se cambia esta sección.
        var validador    = new ValidadorQr();
        var rasterizador = new RasterizadorPdf();

        var orquestador = new OrquestadorComprobante(
            extractorNativo:      new ExtractorQrNativo(validador),
            extractorRasterizado: new ExtractorQrRasterizado(rasterizador, validador, ESCALA),
            decodificador:        new DecodificadorQrAfip(),
            extractorTextoPlano:  new ExtractorTextoCapaDigital(),
            extractorOcr:         new ExtractorTextoOcr(rasterizador, TESSDATA, ESCALA),
            parser:               new ParserCampos()
        );

        var opcionesJson = new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        if (!Directory.Exists(DIRECTORIO)) { Console.WriteLine("La carpeta no existe."); return; }

        bool continuar = true;
        while (continuar)
        {
            Console.WriteLine("=== Selección de comprobantes ===");

            var archivos = Directory.GetFiles(DIRECTORIO, "*.pdf");
            if (archivos.Length == 0) { Console.WriteLine("No se encontraron PDFs."); return; }

            Console.WriteLine("\nArchivos encontrados:");
            for (int i = 0; i < archivos.Length; i++)
                Console.WriteLine($"[{i + 1}] {Path.GetFileName(archivos[i])}");

            Console.Write("\nIngrese el número del archivo a procesar: ");
            if (!int.TryParse(Console.ReadLine(), out int sel) || sel < 1 || sel > archivos.Length)
            { Console.WriteLine("Selección inválida."); continue; }

            string path          = archivos[sel - 1];
            string nombreArchivo = Path.GetFileName(path);
            byte[] pdfBytes      = File.ReadAllBytes(path);

            Console.Clear();
            Console.WriteLine($"Procesando: {nombreArchivo}\n");
            Console.WriteLine("=== INICIANDO PROCESAMIENTO ESTRUCTURADO ===");

            var response = orquestador.Procesar(pdfBytes, nombreArchivo);

            Console.WriteLine("\n================ RESULTADO JSON ================");
            Console.WriteLine(JsonSerializer.Serialize(response, opcionesJson));
            Console.WriteLine("================================================\n");

            Console.Write("¿Procesar otro comprobante? (s/n): ");
            continuar = Console.ReadLine()?.Trim().ToLower() == "s";
            if (continuar) Console.Clear();
        }
    }
}
