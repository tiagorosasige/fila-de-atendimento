using System.Collections.Concurrent;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;

namespace App.Models
{
    /// <summary>Documento da coleção FilaContador: o último número entregue no dia, por tipo de senha.</summary>
    public class FilaContador
    {
        /// <summary>Dia + tipo (ex.: 2026-12-19:A).</summary>
        [BsonId]
        public string Id { get; set; } = "";
        public int Ultima { get; set; }
    }

    /// <summary>Regras da fila. Vale sempre o dia atual, pelo relógio do servidor.</summary>
    public class FilaDeSenhas : IFilaDeSenhas
    {
        private static readonly FilterDefinitionBuilder<FilaSenha> F = Builders<FilaSenha>.Filter;
        private static readonly UpdateDefinitionBuilder<FilaSenha> U = Builders<FilaSenha>.Update;
        // Cada licença tem o seu banco: o índice é conferido uma vez em cada um.
        private static readonly ConcurrentDictionary<string, bool> _indicesCriados = new();

        /// <summary>Teto das listas do dia (fila do guichê e resumo). Um dia de atendimento fica bem abaixo disto.</summary>
        private const int MaximoDeSenhasPorLista = 2000;
        private const int MaximoDeGuiches = 99;

        private readonly IMongoCollection<FilaSenha> _senhas;
        private readonly IMongoCollection<FilaContador> _contadores;

        public FilaDeSenhas(IMongoCollection<FilaSenha> senhas, IMongoCollection<FilaContador> contadores)
        {
            _senhas = senhas;
            _contadores = contadores;
        }

        private static string Hoje => Brasilia.Hoje;

        public async Task<FilaSenha> Retirar(string tipo)
        {
            var dia = Hoje;
            var senha = Nova(dia, tipo, await ProximaSequencia(dia, tipo));
            try
            {
                await _senhas.InsertOneAsync(senha);
                return senha;
            }
            catch (MongoWriteException e) when (e.WriteError.Category == ServerErrorCategory.DuplicateKey)
            {
                // O contador estava atrás das senhas já gravadas hoje: alinha com a última e pega o número seguinte.
                var ultima = await _senhas.Find(x => x.Dia == dia && x.Tipo == tipo)
                    .SortByDescending(x => x.Sequencia).Limit(1).Project(x => x.Sequencia).FirstOrDefaultAsync();
                await _contadores.UpdateOneAsync(
                    Builders<FilaContador>.Filter.Eq(x => x.Id, dia + ":" + tipo),
                    Builders<FilaContador>.Update.Max(x => x.Ultima, ultima));
                senha = Nova(dia, tipo, await ProximaSequencia(dia, tipo));
                await _senhas.InsertOneAsync(senha);
                return senha;
            }
        }

        /// <summary>Soma um no contador do dia e do tipo, em uma só operação: duas retiradas nunca recebem o mesmo número.</summary>
        private async Task<int> ProximaSequencia(string dia, string tipo)
        {
            var contador = await _contadores.FindOneAndUpdateAsync(
                Builders<FilaContador>.Filter.Eq(x => x.Id, dia + ":" + tipo),
                Builders<FilaContador>.Update.Inc(x => x.Ultima, 1),
                new FindOneAndUpdateOptions<FilaContador> { IsUpsert = true, ReturnDocument = ReturnDocument.After });
            return contador.Ultima;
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
            return _senhas.Find(x => x.Dia == dia && x.Status == FilaSenha.Atendendo)
                .Limit(MaximoDeGuiches).ToListAsync();
        }

        /// <summary>Só os campos que o resumo usa.</summary>
        public Task<List<FilaSenha>> Atendidas()
        {
            var dia = Hoje;
            return _senhas.Find(x => x.Dia == dia && x.AtendidaEm != null)
                .Project<FilaSenha>(Builders<FilaSenha>.Projection
                    .Include(x => x.Tipo).Include(x => x.Guiche).Include(x => x.CriadaEm).Include(x => x.AtendidaEm))
                .Limit(MaximoDeSenhasPorLista).ToListAsync();
        }

        public Task<List<FilaSenha>> Esperando()
        {
            var dia = Hoje;
            return _senhas.Find(x => x.Dia == dia && x.Status == FilaSenha.Esperando)
                .Sort(Ordem()).Limit(MaximoDeSenhasPorLista).ToListAsync();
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
            // Quem está na frente, contado no banco: a mesma ordem da fila (prioridade, chegada e, no empate, o Id).
            var naFila = F.Where(x => x.Dia == dia && x.Status == FilaSenha.Esperando);
            var antes = F.Or(
                F.Lt(x => x.Prioridade, senha.Prioridade),
                F.And(F.Eq(x => x.Prioridade, senha.Prioridade), F.Lt(x => x.CriadaEm, senha.CriadaEm)),
                F.And(F.Eq(x => x.Prioridade, senha.Prioridade), F.Eq(x => x.CriadaEm, senha.CriadaEm), F.Lt(x => x.Id, senha.Id)));
            var posicao = await _senhas.CountDocumentsAsync(F.And(naFila, antes));
            var atendendo = await _senhas.CountDocumentsAsync(x => x.Dia == dia && x.Status == FilaSenha.Atendendo);
            var guiches = await (await _senhas.DistinctAsync(x => x.Guiche, x => x.Dia == dia && x.Guiche != null))
                .ToListAsync();

            return Espera.Minutos((int)(posicao + atendendo), guiches.Count);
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
            var banco = _senhas.CollectionNamespace.FullName;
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
