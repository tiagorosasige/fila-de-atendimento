import { Component, DestroyRef, ElementRef, Injector, afterNextRender, computed, inject, signal } from '@angular/core';
import { Estado, TIPOS, api, repetir, semConexao } from './api';
import { Aviso } from './aviso';

// Por aba: sobrevive ao recarregar e permite um guichê diferente em cada janela.
const CHAVE_GUICHE = 'fila-atendimento.guiche';
const ESPERA_LONGA_MIN = 15; // exemplo: a partir daqui o tempo de espera é destacado

type Acao = 'proxima' | 'rechamar' | 'encerrar';

@Component({
  imports: [Aviso],
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
  host: {
    '(document:keydown)': 'tecla($event)',
    '(document:keyup)': 'soltar($event)',
  },
})
export class App {
  protected readonly tipos = TIPOS;
  protected readonly longa = ESPERA_LONGA_MIN * 60;
  protected readonly guiches = Array.from({ length: 10 }, (_, i) => i + 1);
  protected readonly guiche = signal(Number(sessionStorage.getItem(CHAVE_GUICHE)) || null);
  private readonly estado = signal<Estado | null>(null);
  protected readonly carregado = computed(() => this.estado() !== null);
  protected readonly atual = computed(() => this.estado()?.atual ?? null);
  protected readonly esperando = computed(() => this.estado()?.esperando ?? []);
  protected readonly ocupado = signal(false);
  protected readonly semConexao = semConexao;
  // Guichê → senha em atendimento. Nulo até a primeira resposta.
  protected readonly ocupados = signal<Map<number, string> | null>(null);
  private versao = 0; // descarta respostas pedidas antes da última mudança

  private readonly agora = signal(Date.now());
  private readonly inicio = signal(Date.now()); // começo do atendimento atual, no relógio local
  private numeroDoInicio = '';

  protected readonly tempo = computed(() => {
    const total = Math.max(0, Math.floor((this.agora() - this.inicio()) / 1000));
    const dois = (n: number) => String(n).padStart(2, '0');
    const horas = Math.floor(total / 3600);
    return `${horas ? horas + ':' : ''}${dois(Math.floor(total / 60) % 60)}:${dois(total % 60)}`;
  });

  private readonly elemento: ElementRef<HTMLElement> = inject(ElementRef);
  private readonly injector = inject(Injector);

  constructor() {
    const parar = repetir(() => this.atualizar());
    const relogio = setInterval(() => this.agora.set(Date.now()), 250);
    inject(DestroyRef).onDestroy(() => {
      parar();
      clearInterval(relogio);
    });
  }

  protected haQuanto(segundos: number): string {
    const minutos = Math.floor(segundos / 60);
    return minutos ? `${minutos} min` : 'agora';
  }

  protected escolher(guiche: number | null): void {
    this.versao++;
    this.estado.set(null);
    this.guiche.set(guiche);
    if (guiche) {
      sessionStorage.setItem(CHAVE_GUICHE, String(guiche));
      this.atualizar().catch(() => {});
    } else {
      sessionStorage.removeItem(CHAVE_GUICHE);
      this.ocupados.set(null); // não mostra uma situação antiga
      this.atualizar().catch(() => {});
    }
  }

  /** Vale para o botão e para o atalho. */
  protected pode(acao: Acao): boolean {
    if (this.semConexao() || this.ocupado() || !this.carregado()) return false;
    return acao === 'proxima' ? !this.atual() && this.esperando().length > 0 : !!this.atual();
  }

  protected tecla(evento: KeyboardEvent): void {
    // Com Ctrl, Alt ou ⌘ a tecla é do navegador (Ctrl+R recarrega, por exemplo).
    if (!this.guiche() || evento.ctrlKey || evento.altKey || evento.metaKey) return;
    const acoes: Record<string, Acao> = { Space: 'proxima', KeyR: 'rechamar', KeyE: 'encerrar' };
    const acao = acoes[evento.code];
    if (!acao) return;
    evento.preventDefault(); // espaço não rola a página nem aciona o botão em foco
    if (!evento.repeat) void this.agir(acao);
  }

  protected soltar(evento: KeyboardEvent): void {
    if (this.guiche() && evento.code === 'Space') evento.preventDefault();
  }

  protected async agir(acao: Acao): Promise<void> {
    const guiche = this.guiche();
    if (!guiche || !this.pode(acao)) return;
    this.ocupado.set(true);
    // Guarda onde estava cada bilhete da fila, para animar o que for chamado.
    const origens = new Map(
      [...this.elemento.nativeElement.querySelectorAll<HTMLElement>('[data-numero]')].map(
        (el) => [el.dataset['numero'], el.getBoundingClientRect()] as const,
      ),
    );
    try {
      await api.acao(guiche, acao);
      this.versao++;
      await this.atualizar();
      const origem = origens.get(this.atual()?.numero);
      if (acao === 'proxima' && origem) this.voar(origem);
    } catch {
      // o aviso de conexão já aparece
    } finally {
      this.ocupado.set(false);
    }
  }

  /** O bilhete parte do lugar que ocupava na fila e cresce até o atendimento. */
  private voar(origem: DOMRect): void {
    afterNextRender(
      () => {
        const bilhete = this.elemento.nativeElement.querySelector<SVGElement>('.bilhete');
        if (!bilhete) return;
        const fim = bilhete.getBoundingClientRect();
        const x = origem.left + origem.width / 2 - (fim.left + fim.width / 2);
        const y = origem.top + origem.height / 2 - (fim.top + fim.height / 2);
        bilhete.animate(
          [
            { transform: `translate(${x}px, ${y}px) scale(${origem.height / fim.height})`, opacity: 0.4 },
            { transform: 'none', opacity: 1 },
          ],
          { duration: 550, easing: 'cubic-bezier(0.2, 0.8, 0.2, 1)' },
        );
      },
      { injector: this.injector },
    );
  }

  private async atualizar(): Promise<void> {
    const guiche = this.guiche();
    if (!guiche) {
      const lista = await api.ocupados();
      this.ocupados.set(new Map(lista.map((o) => [o.guiche, o.numero])));
      return;
    }
    const versao = this.versao;
    const estado = await api.estado(guiche);
    if (versao !== this.versao) return;
    // Fixa o começo uma vez por senha, para o relógio não oscilar a cada consulta.
    if (estado.atual && estado.atual.numero !== this.numeroDoInicio) {
      this.inicio.set(Date.now() - estado.atual.atendimentoSegundos * 1000);
      this.agora.set(Date.now());
    }
    this.numeroDoInicio = estado.atual?.numero ?? '';
    this.estado.set(estado);
  }
}
