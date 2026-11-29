namespace Negocio
{
    /// <summary>Convierte el teléfono que cargó la persona al formato que pide WhatsApp para Argentina (549 + código de área + número, sin "0" ni "15").</summary>
    public static class TelefonoWhatsApp
    {
        /// <returns>Por ejemplo "5491155551234", o null si no se puede interpretar como celular argentino.</returns>
        public static string? Normalizar(string? telefono)
        {
            if (string.IsNullOrWhiteSpace(telefono)) return null;
            string d = new string(telefono.Where(char.IsDigit).ToArray());
            if (d.StartsWith("00")) d = d[2..];
            if (d.StartsWith("54")) d = d[2..];
            d = d.TrimStart('0');
            if (d.StartsWith("9") && d.Length == 11) d = d[1..];

            // Formato local con "15": código de área (2 a 4 dígitos) + 15 + número. Se saca el 15.
            if (d.Length == 12)
            {
                for (int area = 2; area <= 4; area++)
                    if (d.Substring(area, 2) == "15") { d = d.Remove(area, 2); break; }
            }
            return d.Length == 10 ? "549" + d : null;
        }
    }
}
