namespace App.Models
{
    /// <summary>
    /// Horário de Brasília, qualquer que seja o relógio do servidor.
    /// Os instantes são gravados em UTC; aqui eles são convertidos para exibir e agrupar.
    /// </summary>
    public static class Brasilia
    {
        private static readonly TimeZoneInfo Zona = BuscarZona();

        public static DateTime De(DateTime instante) =>
            TimeZoneInfo.ConvertTimeFromUtc(instante.ToUniversalTime(), Zona);

        /// <summary>O dia atual em Brasília: é o que separa uma fila da outra.</summary>
        public static string Hoje => De(DateTime.UtcNow).ToString("yyyy-MM-dd");

        private static TimeZoneInfo BuscarZona()
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo"); }
            catch (TimeZoneNotFoundException)
            {
                // Windows sem a base IANA usa este nome.
                return TimeZoneInfo.FindSystemTimeZoneById("E. South America Standard Time");
            }
        }
    }
}
