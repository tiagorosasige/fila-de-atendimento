import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { FUSO, TIPOS, Tipo, api, repetir, semConexao } from './api';
import { Aviso } from './aviso';

const VOLTAR_EM_MS = 15000;

@Component({
  imports: [Aviso],
  selector: 'app-retirar',
  styleUrl: './retirar.css',
  templateUrl: './retirar.html',
})
export class Retirar {
  protected readonly tipos = TIPOS;
  protected readonly opcoes: Tipo[] = ['A', 'C', 'P'];
  protected readonly descricoes: Record<Tipo, string> = {
    A: 'Informações, cadastro e outros serviços',
    C: 'Pagamentos e recebimentos',
    P: '60 anos ou mais, gestantes, pessoas com deficiência ou com criança de colo',
  };
  protected readonly retirada = signal<
    (Awaited<ReturnType<typeof api.retirar>> & { hora: string }) | null
  >(null);
  protected readonly espera = computed(() => {
    const minutos = this.retirada()?.minutos;
    return minutos ? `Espera estimada: ${minutos} minutos` : 'Você é o próximo';
  });
  protected readonly ocupado = signal(false);
  protected readonly semConexao = semConexao;
  protected readonly marcas = Array.from({ length: 12 }, (_, i) => i * 30);
  private temporizador?: ReturnType<typeof setTimeout>;

  // O relógio tem 60 minutos; a fatia azul é a espera (cheio a partir de 1 hora).
  protected readonly angulo = computed(() => Math.min(this.retirada()?.minutos ?? 0, 60) * 6);

  protected readonly fatia = computed(() => {
    const graus = Math.min(this.angulo(), 359.99); // um arco de 360° não é desenhado
    const rad = (graus * Math.PI) / 180;
    const x = 55 * Math.sin(rad);
    const y = -55 * Math.cos(rad);
    return `M0 0 L0 -55 A55 55 0 ${graus > 180 ? 1 : 0} 1 ${x} ${y} Z`;
  });

  constructor() {
    // Esta tela não mostra dados ao vivo: consulta só para saber se há conexão.
    const parar = repetir(async () => void (await api.painel()), 2000);
    inject(DestroyRef).onDestroy(() => {
      parar();
      clearTimeout(this.temporizador);
    });
  }

  protected async retirar(tipo: Tipo): Promise<void> {
    if (this.ocupado()) return; // um toque duplo não gera duas senhas
    this.ocupado.set(true);
    try {
      const senha = await api.retirar(tipo);
      const hora = new Date().toLocaleTimeString('pt-BR', { timeZone: FUSO, hour: '2-digit', minute: '2-digit' });
      this.retirada.set({ ...senha, hora });
      this.temporizador = setTimeout(() => this.concluir(), VOLTAR_EM_MS);
    } catch {
      // o aviso de conexão já aparece
    } finally {
      this.ocupado.set(false);
    }
  }

  protected concluir(): void {
    clearTimeout(this.temporizador);
    this.retirada.set(null);
  }
}
