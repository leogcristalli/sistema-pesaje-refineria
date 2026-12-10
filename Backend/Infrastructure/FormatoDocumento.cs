using System.Text.RegularExpressions;

namespace Backend.Infrastructure
{
    // CU011 / CU013 / CU016 / CU018: el número de documento debe corresponder al tipo seleccionado.
    public static class FormatoDocumento
    {
        // Devuelve el mensaje de error o null si el número es válido para ese tipo.
        public static string? Validar(string? tipo, string? numero)
        {
            var nro = (numero ?? "").Trim();
            switch ((tipo ?? "").Trim().ToUpperInvariant())
            {
                case "DNI":
                    return Regex.IsMatch(nro, @"^\d{7,8}$") ? null : "El DNI debe ser numérico y tener 7 u 8 dígitos.";
                case "CI":
                    return Regex.IsMatch(nro, @"^\d{6,10}$") ? null : "La CI debe ser numérica y tener entre 6 y 10 dígitos.";
                case "PASAPORTE":
                    return Regex.IsMatch(nro, @"^[A-Za-z0-9]{6,12}$") ? null : "El pasaporte debe ser alfanumérico y tener entre 6 y 12 caracteres.";
                default:
                    return Regex.IsMatch(nro, @"^[A-Za-z0-9]{6,12}$") ? null : "El número de documento debe ser alfanumérico y tener entre 6 y 12 caracteres.";
            }
        }
    }
}