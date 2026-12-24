using App.Models;
using Microsoft.AspNetCore.Mvc;
using VendaERP.Core;

namespace App.Controllers
{
    /// <summary>
    /// JSON usado pelas telas em Angular. Os POSTs exigem application/json,
    /// o que impede que um formulário de outro site os dispare.
    /// </summary>
    [ApiController]
    [Route("api/fila")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class FilaController : ControllerBase
    {
        private readonly IFilaDeSenhas _fila;

        public FilaController(IServiceProvider servicos, IWebHostEnvironment ambiente, IConfiguration configuracao)
        {
            var comExemplos = ambiente.IsDevelopment() && configuracao["DADOS_DE_EXEMPLO"] == "1";

            // Com exemplos, o DBAccess nem é criado: nada toca no banco.
            if (comExemplos)
            {
                _fila = FilaEmMemoria.Instancia;
                return;
            }
            var banco = servicos.GetRequiredService<DBAccess>();
            _fila = new FilaDeSenhas(banco.GetCollection<FilaSenha>("FilaSenha"), banco.GetCollection<FilaContador>("FilaContador"));
        }

        public record Pedido(string Tipo);

        [HttpGet("guiches")]
        public async Task<object> Ocupados() =>
            (await _fila.EmAtendimento()).Select(x => new { x.Guiche, x.Numero });

        [HttpGet("guiches/{guiche:int:range(1,99)}")]
        public async Task<object> Estado(int guiche)
        {
            var atual = await _fila.Atual(guiche);
            return new
            {
                atual = atual == null ? null : Resumo(atual),
                esperando = (await _fila.Esperando()).Select(Resumo)
            };
        }

        [HttpPost("senhas")]
        [Consumes("application/json")]
        public async Task<IActionResult> Retirar(Pedido pedido)
        {
            if (pedido.Tipo is not ("A" or "C" or "P")) return BadRequest();
            var senha = await _fila.Retirar(pedido.Tipo);
            return Ok(new { senha.Numero, senha.Tipo, minutos = await _fila.MinutosDeEspera(senha) });
        }

        [HttpPost("guiches/{guiche:int:range(1,99)}/proxima")]
        [Consumes("application/json")]
        public async Task<IActionResult> Proxima(int guiche)
        {
            await _fila.ChamarProxima(guiche);
            return NoContent();
        }

        [HttpPost("guiches/{guiche:int:range(1,99)}/rechamar")]
        [Consumes("application/json")]
        public async Task<IActionResult> Rechamar(int guiche)
        {
            await _fila.ChamarDeNovo(guiche);
            return NoContent();
        }

        [HttpPost("guiches/{guiche:int:range(1,99)}/encerrar")]
        [Consumes("application/json")]
        public async Task<IActionResult> Encerrar(int guiche)
        {
            await _fila.Encerrar(guiche);
            return NoContent();
        }

        [HttpGet("resumo")]
        public async Task<object> Resumo() => ResumoDoDia.Montar(await _fila.Atendidas());

        // Sem nomes: o painel é público.
        [HttpGet("painel")]
        public async Task<object> Painel() => (await _fila.UltimasChamadas()).Select(x => new
        {
            id = $"{x.Numero}:{x.ChamadaEm!.Value.Ticks}",
            x.Numero,
            x.Guiche
        });

        private static int Segundos(DateTime desde) =>
            Math.Max(0, (int)(DateTime.UtcNow - desde.ToUniversalTime()).TotalSeconds);

        private static object Resumo(FilaSenha x) => new
        {
            x.Numero,
            x.Tipo,
            x.Nome,
            chegada = Brasilia.De(x.CriadaEm).ToString("HH:mm"),
            x.Chamadas,
            // Segundos calculados aqui, para não depender do relógio de cada máquina.
            esperaSegundos = Segundos(x.CriadaEm),
            atendimentoSegundos = x.AtendidaEm == null ? 0 : Segundos(x.AtendidaEm.Value)
        };
    }
}
