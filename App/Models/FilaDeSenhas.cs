using System.Collections.Concurrent;
using MongoDB.Driver;

namespace App.Models
{
    /// <summary>Regras da fila. Vale sempre o dia atual, pelo relógio do servidor.</summary>
    public class FilaDeSenhas : IFilaDeSenhas
    {
        private static readonly FilterDefinitionBuilder<FilaSenha> F = Builders<FilaSenha>.Filter;
        private static readonly UpdateDefinitionBuilder<FilaSenha> U = Builders<FilaSenha>.Update;
        // Cada licença tem o seu banco: o índice é conferido uma vez em cada um.
        private static readonly ConcurrentDictionary<string, bool> _indicesCriados = new();

        private readonly IMongoCollection<FilaSenha> _senhas;

        public FilaDeSenhas(IMongoCollection<FilaSenha> senhas) => _senhas = senhas;

        private static string Hoje => Brasilia.Hoje;

        public async Task<FilaSenha> Retirar(string tipo)
        {
            var dia = Hoje;
            for (var tentativa = 0; tentativa < 100; tentativa++)
            {
                var ultima = await _senhas.Find(x => x.Dia == dia && x.Tipo == tipo)
                    .SortByDescending(x => x.Sequencia).Limit(1).FirstOrDefaultAsync();
                var senha = Nova(dia, tipo, (ultima?.Sequencia ?? 0) + 1);
                try
                {
                    await _senhas.InsertOneAsync(senha);
                    return senha;
                }
                catch (MongoWriteException e) when (e.WriteError.Category == ServerErrorCategory.DuplicateKey)
                {
                    // Outra pessoa pegou este número ao mesmo tempo: tenta o seguinte.
                }
            }
            throw new InvalidOperationException("Não foi possível gerar a senha.");
        }

        /// <summary>Chama a próxima para o guichê. Se ele já atende alguém, devolve essa senha.</summary>
        public async Task<FilaSenha?> ChamarProxima(int guiche)
        {
            await CriarIndice();
            var atual = await Atual(guiche);
            if (atual != null) return atual;

            var dia = Hoje;
            try
            {
                // Busca e marca em uma só operação: dois guichês não pegam o mesmo documento.
                return await _senhas.FindOneAndUpdateAsync(
                    F.Where(x => x.Dia == dia && x.Status == FilaSenha.Esperando),
                    U.Set(x => x.Status, FilaSenha.Atendendo)
                        .Set(x => x.Guiche, guiche)
                        .Set(x => x.ChamadaEm, DateTime.UtcNow)
                        .Set(x => x.AtendidaEm, DateTime.UtcNow)
                        .Set(x => x.Chamadas, 1),
                    new FindOneAndUpdateOptions<FilaSenha>
                    {
                        Sort = Ordem(),
                        ReturnDocument = ReturnDocument.After
                    });
            }
            catch (MongoCommandException e) when (e.Code == 11000)
            {
                // O mesmo guichê pediu duas vezes ao mesmo tempo: o índice barra a segunda.
                return await Atual(guiche);
            }
        }

        public Task ChamarDeNovo(int guiche) => _senhas.UpdateOneAsync(
            DoGuiche(guiche),
            U.Set(x => x.ChamadaEm, DateTime.UtcNow).Inc(x => x.Chamadas, 1));

        public Task Encerrar(int guiche) => _senhas.UpdateOneAsync(
            DoGuiche(guiche),
            U.Set(x => x.Status, FilaSenha.Encerrada));

        public async Task<FilaSenha?> Atual(int guiche) =>
            await _senhas.Find(DoGuiche(guiche)).FirstOrDefaultAsync();

        public Task<List<FilaSenha>> EmAtendimento()
        {
            var dia = Hoje;
            return _senhas.Find(x => x.Dia == dia && x.Status == FilaSenha.Atendendo).ToListAsync();
        }

        public Task<List<FilaSenha>> Atendidas()
        {
            var dia = Hoje;
            return _senhas.Find(x => x.Dia == dia && x.AtendidaEm != null).ToListAsync();
        }

        public Task<List<FilaSenha>> Esperando()
        {
            var dia = Hoje;
            return _senhas.Find(x => x.Dia == dia && x.Status == FilaSenha.Esperando)
                .Sort(Ordem()).ToListAsync();
        }

        /// <summary>A chamada atual e as quatro anteriores.</summary>
        public Task<List<FilaSenha>> UltimasChamadas()
        {
            var dia = Hoje;
            return _senhas.Find(x => x.Dia == dia && x.ChamadaEm != null)
                .SortByDescending(x => x.ChamadaEm).Limit(5).ToListAsync();
        }

        /// <summary>Estimativa: pessoas na frente, divididas pelos guichês que já chamaram hoje.</summary>
        public async Task<int> MinutosDeEspera(FilaSenha senha)
        {
            var dia = Hoje;
            var esperando = await Esperando();
            var atendendo = await _senhas.CountDocumentsAsync(x => x.Dia == dia && x.Status == FilaSenha.Atendendo);
            var guiches = await (await _senhas.DistinctAsync(x => x.Guiche, x => x.Dia == dia && x.Guiche != null))
                .ToListAsync();

            var posicao = esperando.FindIndex(x => x.Id == senha.Id);
            if (posicao < 0) return 0;
            var naFrente = posicao + (int)atendendo;
            return Espera.Minutos(naFrente, guiches.Count);
        }

        private static FilaSenha Nova(string dia, string tipo, int sequencia)
        {
            var numero = tipo + sequencia.ToString("000");
            return new FilaSenha
            {
                Id = dia + ":" + numero,
                Dia = dia,
                Tipo = tipo,
                Sequencia = sequencia,
                Numero = numero,
                Prioridade = tipo == "P" ? 0 : 1,
                CriadaEm = DateTime.UtcNow
            };
        }

        private static SortDefinition<FilaSenha> Ordem() => Builders<FilaSenha>.Sort
            .Ascending(x => x.Prioridade).Ascending(x => x.CriadaEm).Ascending(x => x.Id);

        private static FilterDefinition<FilaSenha> DoGuiche(int guiche)
        {
            var dia = Hoje;
            return F.Where(x => x.Dia == dia && x.Status == FilaSenha.Atendendo && x.Guiche == guiche);
        }

        /// <summary>Um guichê só pode ter um atendimento aberto por dia.</summary>
        private async Task CriarIndice()
        {
            var banco = string.Join(",", _senhas.Database.Client.Settings.Servers) + "/" + _senhas.CollectionNamespace.FullName;
            if (_indicesCriados.ContainsKey(banco)) return;
            await _senhas.Indexes.CreateOneAsync(new CreateIndexModel<FilaSenha>(
                Builders<FilaSenha>.IndexKeys.Ascending(x => x.Dia).Ascending(x => x.Guiche),
                new CreateIndexOptions<FilaSenha>
                {
                    Unique = true,
                    PartialFilterExpression = F.Eq(x => x.Status, FilaSenha.Atendendo)
                }));
            _indicesCriados[banco] = true;
        }
    }
}
