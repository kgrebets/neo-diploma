import { Service, signal } from '@angular/core';

export interface ToastMessage {
  id: number;
  text: string;
  /** In-app link, e.g. { label: 'До кошика →', url: '/cart' }. */
  link?: { label: string; url: string };
  /** Button, e.g. { label: 'Повернути', run: () => undo() }. */
  action?: { label: string; run: () => void };
}

const DEFAULT_DURATION_MS = 4000;

/** Short notifications at the bottom of the screen ("Додано в кошик", "Видалено"). One at a time. */
@Service()
export class ToastService {
  private readonly current = signal<ToastMessage | null>(null);
  private timer?: ReturnType<typeof setTimeout>;
  private nextId = 1;

  readonly toast = this.current.asReadonly();

  show(text: string, extras: Pick<ToastMessage, 'link' | 'action'> = {}, durationMs = DEFAULT_DURATION_MS): void {
    clearTimeout(this.timer);
    this.current.set({ id: this.nextId++, text, ...extras });
    this.timer = setTimeout(() => this.current.set(null), durationMs);
  }

  dismiss(): void {
    clearTimeout(this.timer);
    this.current.set(null);
  }
}
