import { Component, input } from '@angular/core';

/** BuyKo logo: paw mark plus wordmark. `inverse` is the variant for dark backgrounds. */
@Component({
  selector: 'app-logo',
  template: `
    <svg width="40" height="40" viewBox="0 0 40 40" aria-hidden="true">
      <rect width="40" height="40" rx="12" fill="#17774D" />
      <ellipse cx="20" cy="24.5" rx="7" ry="6" fill="#FFFFFF" />
      <circle cx="12.4" cy="17.4" r="2.7" fill="#FFFFFF" />
      <circle cx="17.3" cy="12.8" r="2.7" fill="#FFFFFF" />
      <circle cx="22.7" cy="12.8" r="2.7" fill="#FFFFFF" />
      <circle cx="27.6" cy="17.4" r="2.7" fill="#FFFFFF" />
    </svg>
    <span class="wordmark">Buy<span class="accent">Ko</span></span>
  `,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: 10px;
    }

    .wordmark {
      font-family: var(--bk-font-display);
      font-size: 24px;
      font-weight: 700;
      letter-spacing: -0.02em;
      color: var(--bk-color-text);
    }

    .accent {
      color: var(--bk-color-primary);
    }

    :host(.inverse) .wordmark {
      color: #fff;
    }

    :host(.inverse) .accent {
      color: #8fd3ae;
    }
  `,
  host: { '[class.inverse]': 'inverse()' },
})
export class Logo {
  readonly inverse = input(false);
}
