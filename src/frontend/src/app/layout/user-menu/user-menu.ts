import { Component, ElementRef, inject, input, signal, viewChild } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthDialogService } from '../../core/auth/auth-dialog-service';
import { User } from '../../core/models/api.models';

/**
 * Signed-in user's button in the header with a drop-down: profile details and saved carts.
 * Disclosure pattern (button + aria-expanded), closes on Escape, an outside click or a choice.
 */
@Component({
  selector: 'app-user-menu',
  imports: [RouterLink],
  host: {
    '(document:click)': 'onDocumentClick($event)',
    '(keydown.escape)': 'close(true)',
  },
  template: `
    <button
      #toggle
      type="button"
      class="bk-btn-ghost toggle"
      aria-controls="user-menu-list"
      [attr.aria-expanded]="expanded()"
      [attr.aria-label]="'Меню профілю: ' + user().name"
      (click)="expanded.set(!expanded())"
    >
      <svg
        width="20"
        height="20"
        viewBox="0 0 24 24"
        fill="none"
        stroke="currentColor"
        stroke-width="2"
        stroke-linecap="round"
        stroke-linejoin="round"
        aria-hidden="true"
      >
        <circle cx="12" cy="8" r="4" />
        <path d="M4 21v-1a6 6 0 0 1 6-6h4a6 6 0 0 1 6 6v1" />
      </svg>
      <span class="toggle__name">{{ user().name }}</span>
      <svg
        class="toggle__chevron"
        width="14"
        height="14"
        viewBox="0 0 24 24"
        fill="none"
        stroke="currentColor"
        stroke-width="2.6"
        stroke-linecap="round"
        stroke-linejoin="round"
        aria-hidden="true"
      >
        <path d="M6 9l6 6 6-6" />
      </svg>
    </button>

    <ul id="user-menu-list" class="menu" [hidden]="!expanded()">
      <li>
        <button type="button" class="menu__item" (click)="openProfile()">Деталі профілю</button>
      </li>
      <li>
        <a class="menu__item" routerLink="/saved-carts" (click)="close()">Збережені кошики</a>
      </li>
    </ul>
  `,
  styles: `
    :host {
      position: relative;
      display: inline-block;
    }

    .toggle__name {
      max-width: 120px;
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .toggle[aria-expanded='true'] .toggle__chevron {
      transform: rotate(180deg);
    }

    .menu {
      position: absolute;
      top: calc(100% + 8px);
      right: 0;
      z-index: 20;
      min-width: 220px;
      margin: 0;
      padding: 8px;
      list-style: none;
      border: 1px solid var(--bk-color-border);
      border-radius: 18px;
      background: var(--bk-color-surface);
      box-shadow: var(--bk-shadow-raised);
    }

    .menu__item {
      display: block;
      width: 100%;
      padding: 12px 14px;
      border: 0;
      border-radius: 12px;
      background: transparent;
      color: var(--bk-color-text);
      font: 700 15px var(--bk-font-body);
      text-align: left;
      text-decoration: none;
      cursor: pointer;
    }

    .menu__item:hover {
      background: var(--bk-color-surface-hover);
      color: var(--bk-color-text);
    }

    @media (max-width: 480px) {
      .toggle__name {
        display: none;
      }
    }
  `,
})
export class UserMenu {
  readonly user = input.required<User>();

  private readonly dialog = inject(AuthDialogService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly toggle = viewChild.required<ElementRef<HTMLButtonElement>>('toggle');

  protected readonly expanded = signal(false);

  protected close(returnFocus = false): void {
    if (!this.expanded()) {
      return;
    }
    this.expanded.set(false);
    if (returnFocus) {
      this.toggle().nativeElement.focus();
    }
  }

  protected openProfile(): void {
    this.close();
    void this.dialog.open('profile');
  }

  protected onDocumentClick(event: MouseEvent): void {
    if (!this.host.nativeElement.contains(event.target as Node)) {
      this.close();
    }
  }
}
