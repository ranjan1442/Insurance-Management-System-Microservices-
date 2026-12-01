import { Injectable } from '@angular/core';
import { Subject } from 'rxjs';

export interface ConfirmOptions {
  title: string;
  message: string;
  confirmText?: string;
  cancelText?: string;
  type?: 'danger' | 'warning' | 'info';
}

export interface DialogState {
  visible: boolean;
  options: ConfirmOptions;
}

@Injectable({ providedIn: 'root' })
export class ConfirmDialogService {
  /** The component subscribes to this to know when to show/hide. */
  readonly state$ = new Subject<DialogState>();

  private resolveFn: ((value: boolean) => void) | null = null;

  private readonly DEFAULT_OPTIONS: ConfirmOptions = {
    title: '',
    message: '',
    confirmText: 'Confirm',
    cancelText: 'Cancel',
    type: 'danger',
  };

  confirm(options: ConfirmOptions): Promise<boolean> {
    const merged: ConfirmOptions = { ...this.DEFAULT_OPTIONS, ...options };
    this.state$.next({ visible: true, options: merged });
    return new Promise(resolve => { this.resolveFn = resolve; });
  }

  resolve(value: boolean): void {
    // Hide first, then settle the promise
    this.state$.next({ visible: false, options: this.DEFAULT_OPTIONS });
    const fn = this.resolveFn;
    this.resolveFn = null;
    fn?.(value);
  }
}
