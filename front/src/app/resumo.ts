import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { FUSO, Resumo as Dados, TIPOS, Tipo, api, repetir } from './api';
import { Aviso } from './aviso';

const MAXIMO_DE_BILHETES = 12; // acima disso, cada bilhete passa a valer mais de um
const PASSO = 24; // altura de um bilhete mais a folga, no SVG

@Component({
  imports: [Aviso],
  selector: 'app-resumo',
  styleUrl: './resumo.css',
  templateUrl: './resumo.html',
})
export class Resumo {
  protected readonly tipos = TIPOS;
  protected readonly ordem: Tipo[] = ['A', 'C', 'P'];
  protected readonly marcas = Array.from({ length: 12 }, (_, i) => i * 30);
  protected readonly dados = signal<Dados | null>(null);
  protected readonly data = new Date().toLocaleDateString('pt-BR', {
    timeZone: FUSO,
    weekday: 'long',
    day: 'numeric',
    month: 'long',
  });

  private campo(tipo: Tipo): 'a' | 'c' | 'p' {
    return tipo.toLowerCase() as 'a' | 'c' | 'p';
  }

  /** Quantos atendimentos um bilhete inteiro representa. */
  protected readonly unidade = computed(() => {
    const maior = Math.max(0, ...(this.dados()?.porHora ?? []).map((h) => h.quantidade));
    return Math.max(1, Math.ceil(maior / MAXIMO_DE_BILHETES));
  });

  // Todas as colunas têm a mesma altura de SVG, para o bilhete ter o mesmo tamanho em todas.
  protected readonly horas = computed(() => {
    const unidade = this.unidade();
    const porHora = this.dados()?.porHora ?? [];
    const linhas = Math.max(8, ...porHora.map((h) => Math.ceil(h.quantidade / unidade) + 2));
    const altura = linhas * PASSO + 36;

    return porHora.map((h) => {
      let base = altura;
      const bilhetes: { chave: string; tipo: Tipo; y: number; altura: number }[] = [];
      for (const tipo of this.ordem) {
        // A sobra da divisão vira um bilhete mais baixo.
        for (let resta = h[this.campo(tipo)], i = 0; resta > 0; resta -= unidade, i++) {
          const alturaDoBilhete = Math.max(8, (PASSO - 3) * Math.min(1, resta / unidade));
          base -= alturaDoBilhete;
          bilhetes.push({ chave: tipo + i, tipo, y: base, altura: alturaDoBilhete });
          base -= 3;
        }
      }
      const descricao =
        `${h.hora}h: ${h.quantidade} atendimentos ` +
        `(${this.ordem.map((t) => `${TIPOS[t]} ${h[this.campo(t)]}`).join(', ')})`;
      return { ...h, bilhetes, altura, topo: base - 6, descricao };
    });
  });

  protected readonly minutos = computed(() => Math.round((this.dados()?.esperaMediaSegundos ?? 0) / 60));

  // O relógio do totem: 60 minutos, a fatia é a espera (cheio a partir de 1 hora).
  protected readonly angulo = computed(() => Math.min(this.minutos(), 60) * 6);
  protected readonly fatia = computed(() => {
    const graus = Math.min(this.angulo(), 359.99);
    const rad = (graus * Math.PI) / 180;
    return `M0 0 L0 -55 A55 55 0 ${graus > 180 ? 1 : 0} 1 ${55 * Math.sin(rad)} ${-55 * Math.cos(rad)} Z`;
  });

  constructor() {
    // Bilhetes e guichês são mantidos entre as consultas: só animam quando aparecem.
    inject(DestroyRef).onDestroy(repetir(async () => this.dados.set(await api.resumo()), 5000));
  }
}
