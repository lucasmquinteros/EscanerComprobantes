using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace clases
{
    public class ComprobanteResponseDto
    {
        [JsonPropertyName("archivoOriginal")] public string ArchivoOriginal { get; set; }
        [JsonPropertyName("estadoExtraccion")] public string EstadoExtraccion { get; set; }
        [JsonPropertyName("fuente")] public FuenteDto Fuente { get; set; } = new FuenteDto();
        [JsonPropertyName("validacionARCA")] public ValidacionArcaDto ValidacionARCA { get; set; } = new ValidacionArcaDto();
        [JsonPropertyName("datosEmisor")] public DatosEmisorDto DatosEmisor { get; set; } = new DatosEmisorDto();
        [JsonPropertyName("datosReceptor")] public DatosReceptorDto DatosReceptor { get; set; } = new DatosReceptorDto();
        [JsonPropertyName("comprobante")] public DetalleComprobanteDto Comprobante { get; set; } = new DetalleComprobanteDto();
        [JsonPropertyName("importes")] public ImportesDto Importes { get; set; } = new ImportesDto();
        [JsonPropertyName("datosVehiculo")] public object DatosVehiculo { get; set; }
        [JsonPropertyName("observaciones")] public string Observaciones { get; set; } = "";
        [JsonPropertyName("confianzaCampos")] public ConfianzaCamposDto ConfianzaCampos { get; set; } = new ConfianzaCamposDto();
    }

    // (Definición breve de las subclases para mantenerlo simple)
    public class FuenteDto { public bool TieneQR { get; set; } public bool TieneCapaTexto { get; set; } public bool RequirioOCR { get; set; } public int Paginas { get; set; } }
    public class ValidacionArcaDto { public string Wscdc { get; set; } public string FechaConsulta { get; set; } public List<string> Observaciones { get; set; } = new List<string>(); }
    public class DatosEmisorDto { public string Cuit { get; set; } public string RazonSocial { get; set; } public string RazonSocialFuente { get; set; } public string CondicionFiscal { get; set; } }
    public class DatosReceptorDto { public string Cuit { get; set; } public string RazonSocial { get; set; } }
    public class DetalleComprobanteDto { public string Tipo { get; set; } public string CodTipComp { get; set; } public int PuntoVenta { get; set; } public long Numero { get; set; } public string NumeroFormateado { get; set; } public string Fecha { get; set; } public string Cae { get; set; } public string VtoCae { get; set; } }
    public class ImportesDto { public decimal ImporteNeto { get; set; } public decimal TotNoGravado { get; set; } public List<IvaDto> Iva { get; set; } = new List<IvaDto>(); public List<PercepcionDto> Percepciones { get; set; } = new List<PercepcionDto>(); public decimal TotPercepciones { get; set; } public decimal Total { get; set; } }
    public class IvaDto { public decimal Alicuota { get; set; } public decimal Base { get; set; } public decimal Monto { get; set; } }
    public class PercepcionDto { public string Tipo { get; set; } public string Jurisdiccion { get; set; } public decimal Monto { get; set; } }
    public class ConfianzaCamposDto
    {
        // Comprobante — 1.0 = viene del QR oficial, 0.80 = texto/OCR, 0.75 = patrón ambiguo
        public decimal Cae                { get; set; }
        public decimal VtoCae             { get; set; }
        public decimal TipoComprobante    { get; set; }
        public decimal Fecha              { get; set; }
        public decimal NumeroComprobante  { get; set; }

        // Emisor
        public decimal CuitEmisor         { get; set; }
        public decimal RazonSocialEmisor  { get; set; }
        public decimal CondicionFiscal    { get; set; }

        // Receptor
        public decimal CuitReceptor       { get; set; }
        public decimal RazonSocialReceptor { get; set; }

        // Importes
        public decimal ImporteNeto        { get; set; }
        public decimal ImporteNoGravado   { get; set; }
        public decimal Iva                { get; set; }
        public decimal Percepciones       { get; set; }
        public decimal Total              { get; set; }
    }


    // Payload del QR de AFIP — se mantiene aquí por ser un contrato de datos, no comportamiento.
    public class AfipQrPayload
    {
        public int     ver        { get; set; }
        public string  fecha      { get; set; }
        public long    cuit       { get; set; }
        public int     ptoVta     { get; set; }
        public int     tipoCmp    { get; set; }
        public long    nroCmp     { get; set; }
        public decimal importe    { get; set; }
        public string  moneda     { get; set; }
        public decimal ctz        { get; set; }
        public int     tipoDocRec { get; set; }
        public long    nroDocRec  { get; set; }
        public string  tipoCodAut { get; set; }
        public long    codAut     { get; set; }
    }
}