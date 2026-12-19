// Chamadas aos endpoints do App (FilaController).
import { signal } from '@angular/core';

export type Tipo = 'A' | 'C' | 'P';

export const FUSO = 'America/Sao_Paulo'; // todas as telas mostram Brasília

export interface Resumo {
  total: number;
  esperaMediaSegundos: number;
  porHora: ({ hora: number; quantidade: number; esperaMediaSegundos: number; a: number; c: number; p: number })[];
  porGuiche: { guiche: number; quantidade: number }[];
}

export const TIPOS: Record<Tipo, string> = { A: 'Atendimento', C: 'Caixa', P: 'Preferencial' };

export interface Senha {
  numero: string;
  tipo: Tipo;
  nome: string | null;
  chegada: string;
  chamadas: number;
  esperaSegundos: number;
  atendimentoSegundos: number;
}

export interface Estado {
  atual: Senha | null;
  esperando: Senha[];
}

export interface Chamada {
  id: string; // muda a cada chamada, inclusive no "chamar de novo"
  numero: string;
  guiche: number;
}

/** Verdadeiro enquanto o último pedido ao App tiver falhado. */
export const semConexao = signal(false);

async function pedir<T>(caminho: string, corpo?: object): Promise<T> {
  try {
    const resposta = await fetch(`/api/fila/${caminho}`, {
      method: corpo ? 'POST' : 'GET',
      headers: corpo ? { 'Content-Type': 'application/json' } : undefined,
      body: corpo ? JSON.stringify(corpo) : undefined,
      signal: AbortSignal.timeout(corpo ? 15000 : 5000), // sem resposta também é queda
    });
    if (!resposta.ok) throw new Error(`Erro ${resposta.status}`);
    const dados = (resposta.status === 204 ? undefined : await resposta.json()) as T;
    semConexao.set(false);
    return dados;
  } catch (erro) {
    semConexao.set(true);
    throw erro;
  }
}

export const api = {
  ocupados: () => pedir<{ guiche: number; numero: string }[]>('guiches'),
  estado: (guiche: number) => pedir<Estado>(`guiches/${guiche}`),
  acao: (guiche: number, acao: 'proxima' | 'rechamar' | 'encerrar') =>
    pedir<void>(`guiches/${guiche}/${acao}`, {}),
  retirar: (tipo: Tipo) =>
    pedir<{ numero: string; tipo: Tipo; minutos: number }>('senhas', { tipo }),
  resumo: () => pedir<Resumo>('resumo'),
  painel: () => pedir<Chamada[]>('painel'),
};

/** Repete a consulta, sempre esperando a anterior terminar. Devolve a função que para. */
export function repetir(consulta: () => Promise<void>, intervaloMs = 1000): () => void {
  let parado = false;
  let temporizador: ReturnType<typeof setTimeout>;
  const rodar = async () => {
    await consulta().catch(() => {}); // falhou: o aviso aparece e tenta de novo
    if (!parado) temporizador = setTimeout(rodar, intervaloMs);
  };
  void rodar();
  return () => {
    parado = true;
    clearTimeout(temporizador);
  };
}
