using clases.interfaces;

namespace clases
{
    public class ValidadorQr : IValidadorQr
    {
        // Usa QrPrefijos.Todos como fuente única — no duplicar la lista aquí.
        public bool EsQrAfipValido(string textoDecodificado)
            => !string.IsNullOrEmpty(textoDecodificado)
               && QrPrefijos.Todos.Any(p => textoDecodificado.StartsWith(p, StringComparison.OrdinalIgnoreCase));
    }
}
