namespace clases.interfaces
{
    // Interpreta texto extraído de un comprobante y rellena los campos del DTO que faltan.
    //
    // Recibe texto crudo (de capa digital o de OCR) y aplica expresiones regulares
    // para detectar: CUIT, CAE, vencimiento CAE, tipo de comprobante, número, fecha,
    // razones sociales, condición fiscal, importes (neto, no gravado, IVA, percepciones, total).
    //
    // Regla fundamental: solo escribe un campo si está vacío.
    // Los datos provenientes del QR tienen confianza 1.0 y no deben ser pisados
    // por datos de texto (confianza 0.75–0.80).
    public interface IParserCampos
    {
        // Parsea el texto e intenta llenar los campos vacíos de response.
        // Actualiza ConfianzaCampos por cada campo que logra extraer.
        void LlenarCampos(string texto, ComprobanteResponseDto response);

        // La idea de esta interfaz es poder delegar campos atomicos, ahora mismo llenar campos
        // es muy ambiguo y tiene una generalizacion de textos. Al escalar agregar metodos como extraerRazSocial, extraerCuit, extraerImportes, etc.
        // podria ser mas claro y testable.
    }
}
