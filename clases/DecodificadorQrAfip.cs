using clases.interfaces;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace clases
{
   // Decodifica el payload Base64 de la URL del QR de AFIP/ARCA y mapea los datos al DTO.
    // Los campos que el QR incluye quedan con confianza 1.0.
    // Los campos que el QR NO incluye (razón social, IVA, percepciones) quedan en null
    // para que el ParserCampos los complete con menor confianza.
    // Para agregar nuevos dominios: editar QrPrefijos.cs — no esta clase. 
    public class DecodificadorQrAfip : IDecodificadorQrAfip
    {
        public ComprobanteResponseDto Decodificar(string qrUrl, string nombreArchivo)
        {
            var response = new ComprobanteResponseDto { ArchivoOriginal = nombreArchivo };
            try
            {
                string? prefijo = QrPrefijos.Todos.FirstOrDefault(p =>
                    qrUrl.StartsWith(p, StringComparison.OrdinalIgnoreCase));

                if (prefijo == null)
                    throw new Exception($"URL no reconocida como AFIP: {qrUrl[..Math.Min(80, qrUrl.Length)]}");

                // Eliminar caracteres inválidos para Base64 que ZXing puede agregar cuando
                // no termina de leer el QR completo (ej: punto final, espacios).
                string base64 = Regex.Replace(qrUrl[prefijo.Length..], @"[^A-Za-z0-9+/]", "");
                int pad       = (4 - base64.Length % 4) % 4;
                base64        = base64.PadRight(base64.Length + pad, '=');

                string jsonAfip = Encoding.UTF8.GetString(Convert.FromBase64String(base64));
                Console.WriteLine($"  [QR] Payload: {jsonAfip}");

                var payload = JsonSerializer.Deserialize<AfipQrPayload>(jsonAfip)
                    ?? throw new Exception("El payload deserializó como null.");

                Mapear(payload, response);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  [QR] Error al procesar payload: {ex.Message}");
                response.EstadoExtraccion = EstadoExtraccion.ERROR.ToString();
            }
            return response;
        }

        private static void Mapear(AfipQrPayload qr, ComprobanteResponseDto r)
        {
            // Emisor
            r.DatosEmisor.Cuit              = FormatearCuit(qr.cuit.ToString());
            r.ConfianzaCampos.CuitEmisor    = 1.0m;

            // Receptor (puede ser 0 para consumidor final)
            if (qr.nroDocRec > 0)
            {
                r.DatosReceptor.Cuit            = FormatearCuit(qr.nroDocRec.ToString());
                r.ConfianzaCampos.CuitReceptor  = 1.0m;
            }

            // Comprobante
            r.Comprobante.CodTipComp            = qr.tipoCmp.ToString("D2");
            r.Comprobante.PuntoVenta            = qr.ptoVta;
            r.Comprobante.Numero                = qr.nroCmp;
            r.Comprobante.NumeroFormateado      = $"{qr.ptoVta:D4}-{qr.nroCmp:D8}";
            r.Comprobante.Fecha                 = qr.fecha;
            r.Comprobante.Cae                   = qr.codAut.ToString();
            r.ConfianzaCampos.Cae               = 1.0m;
            r.ConfianzaCampos.NumeroComprobante = 1.0m;
            r.ConfianzaCampos.Fecha             = 1.0m;

            // Importes — el QR solo trae el total; el desglose (IVA, percepciones) debe venir de texto/OCR
            r.Importes.Total                    = qr.importe;
            r.ConfianzaCampos.Total             = 1.0m;

            r.Fuente.TieneQR    = true;
            r.EstadoExtraccion  = EstadoExtraccion.PARCIAL.ToString();
        }

        private static string FormatearCuit(string raw)
            => raw.Length == 11
                ? $"{raw[..2]}-{raw[2..10]}-{raw[10]}"
                : raw;
    }
}
