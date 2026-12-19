using App.Models;
using Xunit;

namespace Testes
{
    /// <summary>Testes da fila em memória. Não usam banco de dados.</summary>
    public class FilaTests
    {
        // 15h em UTC = meio-dia em Brasília.
        private DateTime _agora = new DateTime(2026, 3, 10, 15, 0, 0, DateTimeKind.Utc);
        private readonly FilaEmMemoria _fila;

        public FilaTests() => _fila = new FilaEmMemoria(() => _agora, comExemplos: false);

        private async Task<string?> Chamar(int guiche) => (await _fila.ChamarProxima(guiche))?.Numero;

        private async Task<string[]> NaFila() => (await _fila.Esperando()).Select(x => x.Numero).ToArray();

        private async Task Retirar(params string[] tipos)
        {
            foreach (var tipo in tipos)
            {
                await _fila.Retirar(tipo);
                _agora = _agora.AddMinutes(1);
            }
        }

        [Fact]
        public async Task Fila_de_exemplo_comeca_como_o_app_a_cria()
        {
            var exemplo = new FilaEmMemoria(() => _agora);

            var esperando = (await exemplo.Esperando()).Select(x => x.Numero);

            Assert.Equal(new[] { "A012", "A013", "A014", "A015", "A016" }, esperando);
            Assert.Equal(11, (await exemplo.Atendidas()).Count);
        }

        [Fact]
        public async Task Ordem_da_fila_e_a_de_chegada()
        {
            await Retirar("A", "C", "A");

            Assert.Equal(new[] { "A001", "C001", "A002" }, await NaFila());
            Assert.Equal("A001", await Chamar(1));
            Assert.Equal("C001", await Chamar(2));
            Assert.Equal("A002", await Chamar(3));
            Assert.Null(await Chamar(4));
        }

        [Fact]
        public async Task Preferencial_passa_a_frente_e_segue_a_propria_ordem()
        {
            await Retirar("A", "C", "P", "A", "P");

            Assert.Equal(new[] { "P001", "P002", "A001", "C001", "A002" }, await NaFila());
            Assert.Equal("P001", await Chamar(1));
            Assert.Equal("P002", await Chamar(2));
            Assert.Equal("A001", await Chamar(3));
        }

        [Fact]
        public async Task Preferencial_nao_interrompe_quem_ja_esta_no_guiche()
        {
            await Retirar("A", "C");
            await Chamar(1);
            await Retirar("P");

            Assert.Equal("A001", await Chamar(1)); // sem encerrar, o guichê continua com a mesma
            await _fila.Encerrar(1);
            Assert.Equal("P001", await Chamar(1));
        }

        [Fact]
        public async Task Virada_do_dia_acontece_a_meia_noite_de_Brasilia()
        {
            _agora = new DateTime(2026, 3, 11, 2, 50, 0, DateTimeKind.Utc); // dia 10, 23h50
            await Retirar("A", "A");
            await Chamar(1);

            _agora = new DateTime(2026, 3, 11, 2, 59, 59, DateTimeKind.Utc); // ainda dia 10
            Assert.Equal(new[] { "A002" }, await NaFila());

            _agora = new DateTime(2026, 3, 11, 3, 0, 0, DateTimeKind.Utc); // dia 11, 0h
            Assert.Empty(await NaFila());
            Assert.Null(await _fila.Atual(1));
            Assert.Empty(await _fila.UltimasChamadas());
            Assert.Empty(await _fila.Atendidas());
            Assert.Equal("A001", (await _fila.Retirar("A")).Numero);
        }

        [Fact]
        public async Task Meia_noite_UTC_nao_reinicia_a_numeracao()
        {
            _agora = new DateTime(2026, 3, 10, 23, 59, 0, DateTimeKind.Utc); // 20h59 em Brasília
            await Retirar("A");
            _agora = new DateTime(2026, 3, 11, 0, 1, 0, DateTimeKind.Utc); // 21h01, mesmo dia

            Assert.Equal("A002", (await _fila.Retirar("A")).Numero);
        }

        [Fact]
        public async Task Senha_repetida_nao_sai_com_retiradas_simultaneas()
        {
            var pedidos = Enumerable.Range(0, 600)
                .Select(i => Task.Run(() => _fila.Retirar(new[] { "A", "C", "P" }[i % 3])));
            var numeros = (await Task.WhenAll(pedidos)).Select(x => x.Numero).ToList();

            var esperados = new[] { "A", "C", "P" }
                .SelectMany(tipo => Enumerable.Range(1, 200).Select(n => tipo + n.ToString("000")));
            Assert.Equal(esperados.OrderBy(x => x), numeros.OrderBy(x => x));
        }

        [Fact]
        public async Task Dois_guiches_nunca_chamam_a_mesma_senha()
        {
            for (var i = 0; i < 50; i++) await _fila.Retirar("A");

            var chamadas = await Task.WhenAll(Enumerable.Range(1, 50).Select(g => Task.Run(() => Chamar(g))));

            Assert.Equal(50, chamadas.Distinct().Count());
            Assert.All(chamadas, numero => Assert.NotNull(numero));
            Assert.Empty(await NaFila());
        }
    }
}
