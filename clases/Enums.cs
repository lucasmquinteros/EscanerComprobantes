namespace clases
{
    public enum Cuadrante { InferiorDerecho, InferiorIzquierdo }

    public enum EstadoExtraccion
    {
        OK,       // todos los campos esenciales extraídos con alta confianza
        PARCIAL,  // al menos CAE y CUIT encontrados; faltan otros campos
        FALLIDO,  // no se pudo extraer ningún dato estructurado
        ERROR     // excepción durante el procesamiento
    }
}
