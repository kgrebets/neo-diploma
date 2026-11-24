import { Component } from '@angular/core';

/** BuyKo logo: a supermarket trolley on the brand-green tile, no wordmark. The link around it carries the name. */
@Component({
  selector: 'app-logo',
  template: `
    <svg width="40" height="40" viewBox="0 0 40 40" aria-hidden="true">
      <rect width="40" height="40" rx="12" fill="#17774D" />
      <g fill="none" stroke="#FFFFFF" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round">
        <path d="M8.5 11h3.4l3.3 13.2h13.4l2.9-9.4H13.1" />
        <path d="M15.2 24.2 14 27.6h15.3" />
      </g>
      <circle cx="16.4" cy="30.6" r="2" fill="#FFFFFF" />
      <circle cx="27.2" cy="30.6" r="2" fill="#FFFFFF" />
    </svg>
  `,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
    }
  `,
})
export class Logo {}
