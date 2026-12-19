namespace App.Models
{
    /// <summary>Operações da fila, sempre sobre o dia atual.</summary>
    public interface IFilaDeSenhas
    {
        Task<FilaSenha> Retirar(string tipo);
        Task<FilaSenha?> ChamarProxima(int guiche);
        Task ChamarDeNovo(int guiche);
        Task Encerrar(int guiche);
        Task<FilaSenha?> Atual(int guiche);
        /// <summary>Todas as que já foram chamadas hoje, para o resumo.</summary>
        Task<List<FilaSenha>> Atendidas();
        /// <summary>Uma senha por guichê ocupado.</summary>
        Task<List<FilaSenha>> EmAtendimento();
        /// <summary>Na ordem em que serão chamadas.</summary>
        Task<List<FilaSenha>> Esperando();
        /// <summary>A chamada atual e as quatro anteriores.</summary>
        Task<List<FilaSenha>> UltimasChamadas();
        Task<int> MinutosDeEspera(FilaSenha senha);
    }

    public static class Espera
    {
        private const int MinutosPorPessoa = 5; // exemplo

        /// <summary>Pessoas na frente, divididas pelos guichês que já chamaram hoje.</summary>
        public static int Minutos(int naFrente, int guiches)
        {
            var total = Math.Max(1, guiches);
            return (naFrente + total - 1) / total * MinutosPorPessoa;
        }
    }
}
