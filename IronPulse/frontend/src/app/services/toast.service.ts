import { Injectable, signal } from '@angular/core';

export interface ToastMessage {
  message: string;
  type?: 'success' | 'error';
}

@Injectable({ providedIn: 'root' })
export class ToastService {
  readonly toast = signal<ToastMessage | null>(null);
  private toastTimer?: ReturnType<typeof setTimeout>;

  show(ev: ToastMessage) {
    this.toast.set(ev);
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = setTimeout(() => this.toast.set(null), 4000);
  }
}
