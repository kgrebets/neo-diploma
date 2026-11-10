import { Component, input, output } from '@angular/core';
import { MAX_CART_QUANTITY } from '../../core/cart/cart-store';

/**
 * − value + control. Emits a step (−1 or +1), not the new value: several fast clicks can arrive before the
 * `value` input is re-rendered, so the parent applies the step to its own current state.
 */
@Component({
  selector: 'app-quantity-stepper',
  template: `
    <button type="button" class="step" aria-label="Зменшити кількість" [disabled]="value() <= min()" (click)="stepped.emit(-1)">
      −
    </button>
    <span class="value" aria-live="polite">{{ value() }}</span>
    <button type="button" class="step" aria-label="Збільшити кількість" [disabled]="value() >= max()" (click)="stepped.emit(1)">
      +
    </button>
  `,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: 8px;
    }

    .step {
      display: flex;
      align-items: center;
      justify-content: center;
      width: var(--stepper-size, 44px);
      height: var(--stepper-size, 44px);
      border: 1.5px solid var(--bk-color-border);
      border-radius: var(--bk-radius-pill);
      background: var(--bk-color-surface);
      font: 700 20px var(--bk-font-body);
      color: var(--bk-color-text);
      cursor: pointer;
      transition: background 0.2s ease;
    }

    .step:hover:not(:disabled) {
      background: var(--bk-color-surface-hover);
    }

    .step:disabled {
      opacity: 0.4;
      cursor: not-allowed;
    }

    .value {
      min-width: 28px;
      font: 800 17px var(--bk-font-body);
      text-align: center;
    }
  `,
  host: { role: 'group', '[attr.aria-label]': 'label()' },
})
export class QuantityStepper {
  readonly value = input.required<number>();
  readonly min = input(1);
  readonly max = input(MAX_CART_QUANTITY);
  readonly label = input('Кількість');
  readonly stepped = output<-1 | 1>();
}
