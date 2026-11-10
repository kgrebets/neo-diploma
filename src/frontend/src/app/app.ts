import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { Footer } from './layout/footer/footer';
import { Header } from './layout/header/header';
import { Toast } from './layout/toast/toast';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, Header, Footer, Toast],
  templateUrl: './app.html',
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      min-height: 100vh;
    }

    main {
      flex: 1;
    }

    .skip-link {
      position: absolute;
      top: -48px;
      left: 16px;
      z-index: 100;
      padding: 10px 16px;
      border-radius: 12px;
      background: var(--bk-color-primary);
      color: #fff;
      font-weight: 700;
      text-decoration: none;
    }

    .skip-link:focus {
      top: 12px;
      color: #fff;
    }
  `,
})
export class App {}
