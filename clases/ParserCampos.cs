using clases.interfaces;
using System.Linq;
using System.Text.RegularExpressions;

namespace clases
{
    // Interpreta texto crudo (de capa digital o de OCR) y rellena los campos del DTO
    // que aún están vacíos. Solo escribe campos sin valor para no pisar datos del QR (confianza 1.0).
    public class ParserCampos : IParserCampos
    {
        // Prefijos de CUIT válidos en Argentina.
        // 20/23/24/27 = personas físicas. 30/33/34 = personas jurídicas.
        // Restringir aquí evita que el OCR matchee otros números de 11 dígitos como CUITs.
        private static readonly string _prefCuit = @"(?:20|23|24|27|30|33|34)";

        // Valida el dígito verificador de un CUIT usando el algoritmo oficial de AFIP.
        // Un CUIT que no pasa esta validación no debe escribirse en el DTO.
        private static bool EsValidoCuit(string cuit)
        {
            string d = cuit.Replace("-", "");
            if (d.Length != 11 || !d.All(char.IsDigit)) return false;

            int[] w = { 5, 4, 3, 2, 7, 6, 5, 4, 3, 2 };
            int suma = 0;
            for (int i = 0; i < 10; i++) suma += (d[i] - '0') * w[i];

            int resto = suma % 11;
            if (resto == 1) return false; // por definición del algoritmo, nunca válido
            int verificador = resto == 0 ? 0 : 11 - resto;
            return verificador == (d[10] - '0');
        }

        public void LlenarCampos(string texto, ComprobanteResponseDto response)
        {
            const RegexOptions I = RegexOptions.IgnoreCase;

            Match Rx(string patron, RegexOptions opts = RegexOptions.None)
                => Regex.Match(texto, patron, opts);

            decimal? ParseMonto(string raw)
            {
                string n = raw.Replace(".", "").Replace(",", ".");
                return decimal.TryParse(n,
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out decimal v) ? v : null;
            }

            // ── CAE ──────────────────────────────────────────────────────────────────
            // Cubre todas las variantes que aparecen en facturas físicas escaneadas:
            //   "CAE: 86184404017135"          → etiqueta mínima
            //   "CAE N°: 86184404017135"       → número ordinal con símbolo °
            //   "CAE Nº 86184404017135"        → variante ° → º
            //   "CAE No: 86184404017135"       → OCR lee ° como letra 'o'
            //   "CAE N. 86184404017135"        → OCR lee ° como punto
            //   "CAE N°86184404017135"         → sin separador tras el °
            // [:\s]* (cero o más) permite que el separador sea opcional o ausente.
            var mCae = Rx(@"CAE\s*(?:N(?:[°º]|o)?\.?\s*)?[:\s]*(\d{14})", I);
            if (mCae.Success && string.IsNullOrEmpty(response.Comprobante.Cae))
            {
                response.Comprobante.Cae        = mCae.Groups[1].Value;
                response.ConfianzaCampos.Cae    = 0.80m;
            }

            // ── Vencimiento CAE ───────────────────────────────────────────────────────
            var mVto = Rx(@"(?:Vto\.?\s*(?:del\s*)?CAE|Fecha\s+de\s+Vto\.?)[:\s]+(\d{2}/\d{2}/\d{4})", I);
            if (mVto.Success && string.IsNullOrEmpty(response.Comprobante.VtoCae))
            {
                response.Comprobante.VtoCae         = mVto.Groups[1].Value;
                response.ConfianzaCampos.VtoCae     = 0.80m;
            }

            // ── CUITs ────────────────────────────────────────────────────────────────
            // Estrategia en dos niveles:
            //   - Prefijo válido + checksum OK  → confianza 0.80
            //   - Prefijo válido + checksum MAL → confianza 0.40, observación al DTO
            //     El OCR puede leer un dígito erróneo; el dato igual se guarda para que
            //     la futura integración con ARCA A13 lo corrija o descarte.
            //   - Prefijo inválido              → descartado (muy probablemente no es CUIT)
            var todosLosCuits = Regex.Matches(texto, $@"\b({_prefCuit}-\d{{8}}-\d)\b")
                                     .Cast<Match>()
                                     .Select(m => m.Groups[1].Value)
                                     .Distinct()
                                     .ToList();

            void AsignarCuit(string cuit, Action<string, decimal> asignar)
            {
                if (EsValidoCuit(cuit))
                {
                    asignar(cuit, 0.80m);
                }
                else
                {
                    // Checksum inválido: OCR probablemente leyó un dígito mal.
                    // Se guarda igual con confianza baja para revisión/validación externa.
                    asignar(cuit, 0.40m);
                    string obs = $"CUIT '{cuit}' no pasa checksum AFIP — posible error de OCR. Validar con ARCA A13.";
                    if (!response.Observaciones.Contains(obs))
                        response.Observaciones += (response.Observaciones.Length > 0 ? " | " : "") + obs;
                }
            }

            if (todosLosCuits.Count >= 1 && string.IsNullOrEmpty(response.DatosEmisor.Cuit))
                AsignarCuit(todosLosCuits[0], (c, conf) =>
                {
                    response.DatosEmisor.Cuit           = c;
                    response.ConfianzaCampos.CuitEmisor = conf;
                });

            if (todosLosCuits.Count >= 2 && string.IsNullOrEmpty(response.DatosReceptor.Cuit))
            {
                string segunda = todosLosCuits[1];
                if (segunda != response.DatosEmisor.Cuit)
                    AsignarCuit(segunda, (c, conf) =>
                    {
                        response.DatosReceptor.Cuit             = c;
                        response.ConfianzaCampos.CuitReceptor   = conf;
                    });
            }

            // ── Tipo de comprobante ───────────────────────────────────────────────────
            var mTipo = Rx(@"\b(Factura|Nota de Cr[eé]dito|Nota de D[eé]bito)\s+([A-Ca-c])\b", I);
            if (mTipo.Success && string.IsNullOrEmpty(response.Comprobante.Tipo))
            {
                response.Comprobante.Tipo                   = $"{mTipo.Groups[1].Value.Trim()} {mTipo.Groups[2].Value.ToUpper()}";
                response.ConfianzaCampos.TipoComprobante    = 0.80m;
            }

            // ── Número formateado XXXX - XXXXXXXX ────────────────────────────────────
            // Facturas físicas imprimen el número con espacios alrededor del guión:
            //   "N° 0032 - 00004933"  o  "0032-00004933"  o  "0032 -00004933"
            // El \s* cubre todas las variantes.
            var mNro = Rx(@"\b(\d{4})\s*-\s*(\d{8})\b");
            if (mNro.Success && string.IsNullOrEmpty(response.Comprobante.NumeroFormateado))
            {
                string pv  = mNro.Groups[1].Value;
                string num = mNro.Groups[2].Value;
                response.Comprobante.NumeroFormateado       = $"{pv}-{num}";
                if (response.Comprobante.PuntoVenta == 0) response.Comprobante.PuntoVenta = int.Parse(pv);
                if (response.Comprobante.Numero     == 0) response.Comprobante.Numero     = long.Parse(num);
                response.ConfianzaCampos.NumeroComprobante  = 0.80m;
            }

            // ── Fecha de emisión ──────────────────────────────────────────────────────
            var mFecha = Rx(@"Fecha[:\s]+(\d{2}/\d{2}/\d{4})", I);
            if (mFecha.Success && string.IsNullOrEmpty(response.Comprobante.Fecha))
            {
                response.Comprobante.Fecha      = mFecha.Groups[1].Value;
                response.ConfianzaCampos.Fecha  = 0.80m;
            }

            // ── Razón social emisor ───────────────────────────────────────────────────
            var mRsE = Rx(@"Raz[oó]n\s+Social[:\s]+(.+?)(?:\r?\n|CUIT|C\.U\.I\.T)", I);
            if (mRsE.Success && string.IsNullOrEmpty(response.DatosEmisor.RazonSocial))
            {
                response.DatosEmisor.RazonSocial                = mRsE.Groups[1].Value.Trim();
                response.DatosEmisor.RazonSocialFuente          = response.Fuente.RequirioOCR ? "OCR" : "TextoPlano";
                response.ConfianzaCampos.RazonSocialEmisor      = 0.75m;
            }

            // ── Condición fiscal emisor ───────────────────────────────────────────────
            // "Consumidor Final" se excluye porque ningún emisor de factura puede tener esa
            // condición. Si aparece en el texto es siempre del receptor y no del emisor.
            var mCf = Rx(@"\b(Responsable Inscripto|Monotributista|No Responsable|Exento)\b", I);
            if (mCf.Success && string.IsNullOrEmpty(response.DatosEmisor.CondicionFiscal))
            {
                response.DatosEmisor.CondicionFiscal        = mCf.Value.Trim();
                response.ConfianzaCampos.CondicionFiscal    = 0.80m;
            }

            // ── Razón social receptor ─────────────────────────────────────────────────
            // AFIP imprime "Señor(es):" con paréntesis literales. El OCR los puede conservar
            // como texto. El regex los consume explícitamente para no capturarlos como nombre.
            var mRsR = Rx(@"Se[ñn]or\s*(?:\(es\)|es)?\s*[:\s]+(.+?)\s*(?:CUIT|C\.U\.I\.T|Domicilio|-\s*\()", I);
            if (mRsR.Success && string.IsNullOrEmpty(response.DatosReceptor.RazonSocial))
            {
                string nombre = mRsR.Groups[1].Value.Trim();
                // Limpiar residuos del OCR: "(es):" al principio si el regex no los consumió
                nombre = Regex.Replace(nombre, @"^\s*\(es\)\s*[:\s]*", "", RegexOptions.IgnoreCase);
                if (!string.IsNullOrWhiteSpace(nombre))
                {
                    response.DatosReceptor.RazonSocial              = nombre;
                    response.ConfianzaCampos.RazonSocialReceptor    = 0.75m;
                }
            }

            // ── Importe neto gravado ──────────────────────────────────────────────────
            var mNeto = Rx(@"Importe Neto Gravado[:\s\$]+([\d\.,]+)", I);
            if (mNeto.Success && response.Importes.ImporteNeto == 0)
            {
                var v = ParseMonto(mNeto.Groups[1].Value);
                if (v.HasValue) { response.Importes.ImporteNeto = v.Value; response.ConfianzaCampos.ImporteNeto = 0.80m; }
            }

            // ── Importe no gravado ────────────────────────────────────────────────────
            var mNoGrav = Rx(@"(?:No\s+Gravado|Importe\s+No\s+Gravado)[:\s\$]+([\d\.,]+)", I);
            if (mNoGrav.Success && response.Importes.TotNoGravado == 0)
            {
                var v = ParseMonto(mNoGrav.Groups[1].Value);
                if (v.HasValue) { response.Importes.TotNoGravado = v.Value; response.ConfianzaCampos.ImporteNoGravado = 0.80m; }
            }

            // ── IVA por alícuota ──────────────────────────────────────────────────────
            if (!response.Importes.Iva.Any())
            {
                foreach (Match mi in Regex.Matches(texto, @"I\.?V\.?A\.?\s+(\d{1,2}(?:[,\.]\d+)?)\s*%[:\s\$]+([\d\.,]+)", I))
                {
                    var alicuota = ParseMonto(mi.Groups[1].Value);
                    var monto    = ParseMonto(mi.Groups[2].Value);
                    if (alicuota.HasValue && monto.HasValue)
                        response.Importes.Iva.Add(new IvaDto { Alicuota = alicuota.Value, Monto = monto.Value });
                }
                if (response.Importes.Iva.Any()) response.ConfianzaCampos.Iva = 0.80m;
            }

            // ── Total percepciones ────────────────────────────────────────────────────
            var mTotPerc = Rx(@"Total\s+Percepciones?[:\s\$]+([\d\.,]+)", I);
            if (mTotPerc.Success && response.Importes.TotPercepciones == 0)
            {
                var v = ParseMonto(mTotPerc.Groups[1].Value);
                if (v.HasValue) { response.Importes.TotPercepciones = v.Value; response.ConfianzaCampos.Percepciones = 0.75m; }
            }

            // ── Percepción IIBB desglosada ────────────────────────────────────────────
            if (!response.Importes.Percepciones.Any())
            {
                foreach (Match mp in Regex.Matches(texto,
                    @"Percepci[oó]n\s+(IIBB|Ing\.?\s+Brutos?|Ingresos\s+Brutos?)(?:\s+([A-Za-z\s]+?))?\s*[:\$]\s*([\d\.,]+)", I))
                {
                    var monto = ParseMonto(mp.Groups[3].Value);
                    if (monto.HasValue)
                        response.Importes.Percepciones.Add(new PercepcionDto
                        {
                            Tipo = "IIBB",
                            Jurisdiccion = mp.Groups[2].Value.Trim(),
                            Monto = monto.Value
                        });
                }
                if (response.Importes.Percepciones.Any()) response.ConfianzaCampos.Percepciones = 0.75m;
            }

            // ── Importe total ─────────────────────────────────────────────────────────
            var mTotal = Rx(@"Importe\s+Total[:\s\$]+([\d\.,]+)", I);
            if (mTotal.Success && response.Importes.Total == 0)
            {
                var v = ParseMonto(mTotal.Groups[1].Value);
                if (v.HasValue) { response.Importes.Total = v.Value; response.ConfianzaCampos.Total = 0.80m; }
            }

            // ── Estado final ──────────────────────────────────────────────────────────
            if (!string.IsNullOrEmpty(response.Comprobante.Cae) && !string.IsNullOrEmpty(response.DatosEmisor.Cuit))
                response.EstadoExtraccion = EstadoExtraccion.PARCIAL.ToString();
        }
    }
}
