namespace App.Models
{
    /// <summary>
    /// Números do dia. Um atendimento conta a partir da primeira chamada, e a espera vai
    /// da retirada até essa primeira chamada (AtendidaEm): chamar de novo não a altera.
    /// </summary>
    public static class ResumoDoDia
    {
        public static object Montar(IReadOnlyCollection<FilaSenha> atendidas)
        {
            var itens = atendidas.Where(x => x.AtendidaEm != null).Select(x => new
            {
                Hora = Brasilia.De(x.AtendidaEm!.Value).Hour,
                x.Guiche,
                x.Tipo,
                Espera = Math.Max(0, (x.AtendidaEm.Value.ToUniversalTime() - x.CriadaEm.ToUniversalTime()).TotalSeconds)
            }).ToList();

            var primeira = itens.Count == 0 ? 0 : itens.Min(x => x.Hora);
            var ultima = itens.Count == 0 ? -1 : itens.Max(x => x.Hora);

            return new
            {
                total = itens.Count,
                esperaMediaSegundos = itens.Count == 0 ? 0 : (int)itens.Average(x => x.Espera),
                // Inclui as horas sem atendimento no meio do período.
                porHora = Enumerable.Range(primeira, ultima - primeira + 1).Select(hora =>
                {
                    var daHora = itens.Where(x => x.Hora == hora).ToList();
                    return new
                    {
                        hora,
                        quantidade = daHora.Count,
                        A = daHora.Count(x => x.Tipo == "A"),
                        C = daHora.Count(x => x.Tipo == "C"),
                        P = daHora.Count(x => x.Tipo == "P"),
                        esperaMediaSegundos = daHora.Count == 0 ? 0 : (int)daHora.Average(x => x.Espera)
                    };
                }),
                porGuiche = Enumerable.Range(1, 10).Select(guiche => new
                {
                    guiche,
                    quantidade = itens.Count(x => x.Guiche == guiche)
                })
            };
        }
    }
}
