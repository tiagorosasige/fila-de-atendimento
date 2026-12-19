import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';
import { Painel } from './app/painel';
import { Resumo } from './app/resumo';
import { Retirar } from './app/retirar';

// Cada view Razor traz o seu elemento; sobe o componente correspondente.
const tela = document.querySelector('app-painel')
  ? Painel
  : document.querySelector('app-retirar')
    ? Retirar
    : document.querySelector('app-resumo')
      ? Resumo
      : App;

bootstrapApplication(tela, appConfig)
  .catch((err) => console.error(err));
