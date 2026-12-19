import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { Chamada, FUSO, TIPOS, Tipo, api, repetir, semConexao } from './api';
import { Aviso } from './aviso';

@Component({
  imports: [Aviso],
  selector: 'app-painel',
  styleUrl: './painel.css',
  templateUrl: './painel.html',
  host: {
    '[attr.data-tipo]': 'atual() ? tipo(atual()!.numero) : null',
    '[class.sem-conexao]': 'semConexao()',
  },
})
export class Painel {
  protected readonly tipos = TIPOS;
  protected readonly semConexao = semConexao;
  protected readonly chamadas = signal<Chamada[]>([]);
  protected readonly atual = computed(() => this.chamadas()[0]);
  protected readonly somAtivo = signal(false);
  private readonly agora = signal(new Date());
  protected readonly hora = computed(() =>
    this.agora().toLocaleTimeString('pt-BR', { timeZone: FUSO, hour: '2-digit', minute: '2-digit' }),
  );
  protected readonly data = computed(() =>
    this.agora().toLocaleDateString('pt-BR', { timeZone: FUSO, weekday: 'long', day: 'numeric', month: 'long' }),
  );
  private audio?: AudioContext;
  private primeira = true;

  constructor() {
    const parar = repetir(() => this.atualizar());
    const relogio = setInterval(() => this.agora.set(new Date()), 1000);
    inject(DestroyRef).onDestroy(() => {
      parar();
      clearInterval(relogio);
    });
  }

  /** A primeira letra da senha é o serviço. */
  protected tipo(numero: string): Tipo {
    return numero[0] as Tipo;
  }

  private async atualizar(): Promise<void> {
    const novas = await api.painel(); // se falhar, fica na tela o que já estava
    const mudou = novas[0] && novas[0].id !== this.chamadas()[0]?.id;
    this.chamadas.set(novas);
    if (mudou && !this.primeira) this.tocar(); // ao abrir o painel, não toca
    this.primeira = false;
  }

  // O navegador só libera áudio depois de um clique na página.
  protected async ativarSom(): Promise<void> {
    this.audio ??= new AudioContext();
    await this.audio.resume();
    this.somAtivo.set(true);
    this.tocar();
  }

  /** Dois toques curtos, gerados na hora (sem arquivo de áudio). */
  private tocar(): void {
    const audio = this.audio;
    if (!audio) return;
    [880, 660].forEach((frequencia, i) => {
      const inicio = audio.currentTime + i * 0.25;
      const som = audio.createOscillator();
      const volume = audio.createGain();
      som.frequency.value = frequencia;
      volume.gain.setValueAtTime(0.4, inicio);
      volume.gain.exponentialRampToValueAtTime(0.001, inicio + 0.4);
      som.connect(volume).connect(audio.destination);
      som.start(inicio);
      som.stop(inicio + 0.4);
    });
  }
}
