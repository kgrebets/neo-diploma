import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ToastService } from '../../core/toast/toast-service';

/** Renders the current toast. The live region is always in the DOM so screen readers announce new messages. */
@Component({
  selector: 'app-toast',
  imports: [RouterLink],
  template: `
    <div class="region" role="status" aria-live="polite">
      @if (toasts.toast(); as toast) {
        <div class="toast">
          <span>{{ toast.text }}</span>
          @if (toast.link; as link) {
            <a class="toast__link" [routerLink]="link.url" (click)="toasts.dismiss()">{{ link.label }}</a>
          }
          @if (toast.action; as action) {
            <button type="button" class="toast__link" (click)="action.run(); toasts.dismiss()">{{ action.label }}</button>
          }
        </div>
      }
    </div>
  `,
  styles: `
    .region {
      position: fixed;
      bottom: 24px;
      left: 50%;
      z-index: 50;
      max-width: calc(100vw - 32px);
      transform: translateX(-50%);
    }

    .toast {
      display: flex;
      align-items: center;
      gap: 16px;
      padding: 14px 16px 14px 20px;
      border: 1px solid rgb(255 255 255 / 18%); /* stays visible over the dark footer */
      border-radius: 18px;
      background: var(--bk-color-dark);
      color: #fff;
      font-size: 15px;
      font-weight: 600;
      box-shadow: 0 20px 40px -16px rgb(16 35 28 / 50%);
      animation: toast-in 0.25s ease;
    }

    .toast__link {
      flex-shrink: 0;
      padding: 0;
      border: 0;
      background: none;
      color: #8fd3ae;
      font: 800 15px var(--bk-font-body);
      text-decoration: none;
      white-space: nowrap;
      cursor: pointer;
    }

    @keyframes toast-in {
      from {
        opacity: 0;
        transform: translateY(16px);
      }
    }
  `,
})
export class Toast {
  protected readonly toasts = inject(ToastService);
}
