import { Component } from '@angular/core';
import { semConexao } from './api';

/** Faixa de aviso usada nas três telas. Some sozinha quando a conexão volta. */
@Component({
  selector: 'app-aviso',
  template: `
    <div role="alert">
      @if (semConexao()) {
        <p>Sem conexão com o sistema. Tentando de novo…</p>
      }
    </div>
  `,
  styles: `
    p {
      position: fixed;
      z-index: 100;
      left: 0;
      right: 0;
      top: 0;
      margin: 0;
      padding: 1rem;
      background: #b00020;
      color: #fff;
      font-size: 1.75rem;
      font-weight: 700;
      text-align: center;
    }
  `,
})
export class Aviso {
  protected readonly semConexao = semConexao;
}
