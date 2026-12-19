namespace App.Models
{
    /// <summary>
    /// Fila de exemplo para desenvolvimento: vive só na memória, não toca no banco
    /// e volta ao início quando o app reinicia ou o dia muda.
    /// </summary>
    public class FilaEmMemoria : IFilaDeSenhas
    {
        public static readonly FilaEmMemoria Instancia = new FilaEmMemoria();

        private readonly object _trava = new object();
        private readonly List<FilaSenha> _senhas = new List<FilaSenha>();
        private string _dia = "";
        private readonly Func<DateTime> _relogio; // devolve o instante em UTC
        private readonly bool _comExemplos;

        /// <summary>Os testes passam o próprio relógio e começam com a fila vazia.</summary>
        public FilaEmMemoria(Func<DateTime>? relogio = null, bool comExemplos = true)
        {
            _relogio = relogio ?? (() => DateTime.UtcNow);
            _comExemplos = comExemplos;
        }

        public Task<FilaSenha> Retirar(string tipo) => Executar(() =>
        {
            var ultima = _senhas.Where(x => x.Tipo == tipo).Select(x => x.Sequencia).DefaultIfEmpty(0).Max();
            var senha = Nova(tipo, ultima + 1, null);
            _senhas.Add(senha);
            return Copia(senha);
        });

        public Task<FilaSenha?> ChamarProxima(int guiche) => Executar(() =>
        {
            var senha = DoGuiche(guiche);
            if (senha == null)
            {
                senha = NaFila().FirstOrDefault();
                if (senha == null) return null;
                senha.Status = FilaSenha.Atendendo;
                senha.Guiche = guiche;
                senha.ChamadaEm = _relogio();
                senha.AtendidaEm = _relogio();
                senha.Chamadas = 1;
            }
            return Copia(senha);
        });

        public Task ChamarDeNovo(int guiche) => Executar(() =>
        {
            var senha = DoGuiche(guiche);
            if (senha != null)
            {
                senha.ChamadaEm = _relogio();
                senha.Chamadas++;
            }
            return true;
        });

        public Task Encerrar(int guiche) => Executar(() =>
        {
            var senha = DoGuiche(guiche);
            if (senha != null) senha.Status = FilaSenha.Encerrada;
            return true;
        });

        public Task<FilaSenha?> Atual(int guiche) => Executar(() =>
        {
            var senha = DoGuiche(guiche);
            return senha == null ? null : Copia(senha);
        });

        public Task<List<FilaSenha>> EmAtendimento() => Executar(() => _senhas
            .Where(x => x.Status == FilaSenha.Atendendo).Select(Copia).ToList());

        public Task<List<FilaSenha>> Atendidas() => Executar(() => _senhas
            .Where(x => x.AtendidaEm != null).Select(Copia).ToList());

        public Task<List<FilaSenha>> Esperando() => Executar(() => NaFila().Select(Copia).ToList());

        public Task<List<FilaSenha>> UltimasChamadas() => Executar(() => _senhas
            .Where(x => x.ChamadaEm != null)
            .OrderByDescending(x => x.ChamadaEm).Take(5).Select(Copia).ToList());

        public Task<int> MinutosDeEspera(FilaSenha senha) => Executar(() =>
        {
            var posicao = NaFila().ToList().FindIndex(x => x.Id == senha.Id);
            if (posicao < 0) return 0;
            var atendendo = _senhas.Count(x => x.Status == FilaSenha.Atendendo);
            var guiches = _senhas.Where(x => x.Guiche != null).Select(x => x.Guiche).Distinct().Count();
            return Espera.Minutos(posicao + atendendo, guiches);
        });

        // Uma operação por vez: é o que impede senha repetida e chamada em dobro.
        private Task<T> Executar<T>(Func<T> operacao)
        {
            lock (_trava)
            {
                var hoje = Brasilia.De(_relogio()).ToString("yyyy-MM-dd");
                if (_dia != hoje) Recomecar(hoje);
                return Task.FromResult(operacao());
            }
        }

        private void Recomecar(string dia)
        {
            _dia = dia;
            _senhas.Clear();
            if (!_comExemplos) return;
            CriarHistorico();

            string[] nomes = { "Maria Souza", "João Pereira", "Ana Lima", "Carlos Rocha", "Fernanda Alves" };
            for (var i = 0; i < nomes.Length; i++)
            {
                var senha = Nova("A", 12 + i, nomes[i]);
                senha.CriadaEm = _relogio().AddMinutes(-(22 - 4 * i)); // esperas variadas
                _senhas.Add(senha);
            }
        }

        /// <summary>Atendimentos já encerrados (onze, dos três serviços), para o resumo ter o que mostrar.</summary>
        private void CriarHistorico()
        {
            int[] haMinutos = { 200, 185, 170, 150, 130, 110, 95, 70, 50, 35, 26 };
            for (var i = 0; i < haMinutos.Length; i++)
            {
                var chamada = _relogio().AddMinutes(-haMinutos[i]);
                var retirada = chamada.AddMinutes(-(3 + i * 5 % 13));
                // Logo depois da meia-noite não há histórico: ele seria de ontem.
                if (Brasilia.De(retirada).ToString("yyyy-MM-dd") != _dia) continue;

                // Os três serviços aparecem no resumo; cada um com a sua numeração.
                var tipo = i % 4 == 1 ? "C" : i % 4 == 3 ? "P" : "A";
                var senha = Nova(tipo, tipo == "A" ? i + 1 : i / 4 + 1, null);
                senha.CriadaEm = retirada;
                senha.AtendidaEm = senha.ChamadaEm = chamada;
                senha.Chamadas = 1;
                senha.Guiche = 1 + i * 2 % 3;
                senha.Status = FilaSenha.Encerrada;
                _senhas.Add(senha);
            }
        }

        private FilaSenha Nova(string tipo, int sequencia, string? nome)
        {
            var numero = tipo + sequencia.ToString("000");
            return new FilaSenha
            {
                Id = _dia + ":" + numero,
                Dia = _dia,
                Tipo = tipo,
                Sequencia = sequencia,
                Numero = numero,
                Nome = nome,
                Prioridade = tipo == "P" ? 0 : 1,
                CriadaEm = _relogio()
            };
        }

        // OrderBy é estável: dentro da mesma prioridade, vale a ordem de chegada.
        private IEnumerable<FilaSenha> NaFila() => _senhas
            .Where(x => x.Status == FilaSenha.Esperando).OrderBy(x => x.Prioridade);

        private FilaSenha? DoGuiche(int guiche) =>
            _senhas.FirstOrDefault(x => x.Status == FilaSenha.Atendendo && x.Guiche == guiche);

        // Quem chama recebe uma cópia, para não ler um objeto que outra requisição está mudando.
        private static FilaSenha Copia(FilaSenha x) => new FilaSenha
        {
            Id = x.Id,
            Dia = x.Dia,
            Tipo = x.Tipo,
            Sequencia = x.Sequencia,
            Numero = x.Numero,
            Nome = x.Nome,
            Prioridade = x.Prioridade,
            Status = x.Status,
            CriadaEm = x.CriadaEm,
            Guiche = x.Guiche,
            ChamadaEm = x.ChamadaEm,
            AtendidaEm = x.AtendidaEm,
            Chamadas = x.Chamadas
        };
    }
}
