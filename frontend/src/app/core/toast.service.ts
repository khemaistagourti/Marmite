import { Injectable, signal } from '@angular/core';

export interface Toast {
  id: number;
  kind: 'success' | 'error' | 'info';
  text: string;
}

@Injectable({ providedIn: 'root' })
export class ToastService {
  private nextId = 1;
  private readonly _items = signal<Toast[]>([]);
  readonly items = this._items.asReadonly();

  success(text: string): void {
    this.push('success', text);
  }

  error(text: string): void {
    this.push('error', text, 6000);
  }

  info(text: string): void {
    this.push('info', text);
  }

  dismiss(id: number): void {
    this._items.update((items) => items.filter((t) => t.id !== id));
  }

  private push(kind: Toast['kind'], text: string, ttl = 4000): void {
    const id = this.nextId++;
    this._items.update((items) => [...items, { id, kind, text }]);
    setTimeout(() => this.dismiss(id), ttl);
  }
}
