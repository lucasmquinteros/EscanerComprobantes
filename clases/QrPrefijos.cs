namespace clases
{
    // Fuente única de todos los prefijos de URL válidos para QR de AFIP/ARCA.
    // Tanto ValidadorQr como DecodificadorQrAfip usan esta lista — modificar aquí
    // para agregar nuevos dominios sin tocar las otras clases.
    internal static class QrPrefijos
    {
        internal static readonly string[] Todos =
        {
            // Dominio original AFIP — el más común en facturas anteriores a 2024
            "http://www.afip.gob.ar/fe/qr/?p=",
            "https://www.afip.gob.ar/fe/qr/?p=",

            // Dominio ARCA — reemplaza a AFIP desde 2024
            "http://www.arca.gob.ar/fe/qr/?p=",
            "https://www.arca.gob.ar/fe/qr/?p=",

            // Servicios web AFIP — CAE y CAEA (modalidad sin conexión)
            "https://serviciosweb.afip.gob.ar/genericos/comprobantes/cae.aspx?p=",
            "https://serviciosweb.afip.gob.ar/genericos/comprobantes/caea.aspx?p=",

            // Servicios web ARCA — equivalentes al bloque anterior bajo el nuevo dominio
            "https://serviciosweb.arca.gob.ar/genericos/comprobantes/cae.aspx?p=",
            "https://serviciosweb.arca.gob.ar/genericos/comprobantes/caea.aspx?p=",
        };
    }
}
