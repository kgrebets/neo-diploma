import { Component } from '@angular/core';
import { CategoryGrid } from './category-grid/category-grid';
import { HeroAside } from './hero-aside/hero-aside';
import { Hero } from './hero/hero';

/** Start page (design: docs/design/index.html). */
@Component({
  selector: 'app-home',
  imports: [Hero, HeroAside, CategoryGrid],
  template: `
    <section class="promo bk-container" aria-label="Промо">
      <app-hero />
      <app-hero-aside />
    </section>
    <app-category-grid />
  `,
  styles: `
    .promo {
      display: flex;
      flex-wrap: wrap;
      gap: 24px;
      padding-top: 32px;
    }

    @media (max-width: 640px) {
      .promo {
        padding-top: 16px;
      }
    }
  `,
})
export class Home {}
