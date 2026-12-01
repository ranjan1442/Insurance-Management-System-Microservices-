import { Component, OnInit, OnDestroy, ChangeDetectorRef, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Subscription } from 'rxjs';
import { ConfirmDialogService, ConfirmOptions } from './confirm-dialog.service';

@Component({
  selector: 'app-confirm-dialog',
  standalone: true,
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (visible) {
      <div class="overlay" (click)="onCancel()">
        <div class="dialog" (click)="$event.stopPropagation()">
          <div class="dialog-icon" [ngClass]="opts.type">
            <span class="material-symbols-outlined" style="font-variation-settings:'FILL' 1">
              {{ opts.type === 'danger' ? 'warning' : 'info' }}
            </span>
          </div>
          <h3 class="dialog-title">{{ opts.title }}</h3>
          <p class="dialog-message">{{ opts.message }}</p>
          <div class="dialog-actions">
            <button class="btn-cancel" type="button" (click)="onCancel()">
              {{ opts.cancelText || 'Cancel' }}
            </button>
            <button class="btn-confirm" type="button" [ngClass]="opts.type" (click)="onConfirm()">
              {{ opts.confirmText || 'Confirm' }}
            </button>
          </div>
        </div>
      </div>
    }
  `,
  styles: [`
    .overlay {
      position: fixed; inset: 0;
      background: rgba(0,0,0,0.6);
      display: flex; align-items: center; justify-content: center;
      z-index: 10000;
      animation: fadeIn 0.15s ease;
    }
    .dialog {
      background: #1f1f28;
      border: 1px solid rgba(70,69,85,0.3);
      border-radius: 12px;
      padding: 2rem;
      width: 100%;
      max-width: 420px;
      text-align: center;
      animation: scaleIn 0.15s ease;
    }
    .dialog-icon {
      width: 52px; height: 52px;
      border-radius: 50%;
      display: flex; align-items: center; justify-content: center;
      margin: 0 auto 1rem;
      .material-symbols-outlined { font-size: 26px; }
      &.danger  { background: rgba(248,113,113,0.15); color: #f87171; }
      &.warning { background: rgba(251,191,36,0.15);  color: #fbbf24; }
      &.info    { background: rgba(129,140,248,0.15); color: #818cf8; }
    }
    .dialog-title   { font-size: 1.1rem; font-weight: 700; color: #f1f5f9; margin-bottom: 0.5rem; }
    .dialog-message { font-size: 0.875rem; color: #64748b; line-height: 1.6; margin-bottom: 1.5rem; }
    .dialog-actions { display: flex; gap: 0.75rem; justify-content: center; }
    .btn-cancel {
      padding: 0.65rem 1.5rem;
      background: transparent;
      border: 1px solid rgba(70,69,85,0.5);
      color: #94a3b8;
      border-radius: 8px;
      font-size: 0.875rem;
      font-weight: 600;
      cursor: pointer;
      font-family: 'Manrope', sans-serif;
      &:hover { background: rgba(255,255,255,0.05); }
    }
    .btn-confirm {
      padding: 0.65rem 1.5rem;
      border: none;
      border-radius: 8px;
      font-size: 0.875rem;
      font-weight: 600;
      cursor: pointer;
      font-family: 'Manrope', sans-serif;
      &.danger  { background: rgba(248,113,113,0.2); color: #f87171; }
      &.warning { background: rgba(251,191,36,0.2);  color: #fbbf24; }
      &.info    { background: rgba(129,140,248,0.2); color: #818cf8; }
    }
    @keyframes fadeIn  { from { opacity: 0; } to { opacity: 1; } }
    @keyframes scaleIn { from { transform: scale(0.95); opacity: 0; } to { transform: scale(1); opacity: 1; } }
  `]
})
export class ConfirmDialogComponent implements OnInit, OnDestroy {
  visible = false;
  opts: ConfirmOptions = { title: '', message: '' };

  private sub!: Subscription;

  constructor(
    private dialogService: ConfirmDialogService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.sub = this.dialogService.state$.subscribe(state => {
      this.visible = state.visible;
      this.opts    = state.options;
      // detectChanges() is safe here — the view is fully initialized by ngOnInit.
      this.cdr.detectChanges();
    });
  }

  ngOnDestroy(): void {
    this.sub?.unsubscribe();
  }

  onConfirm(): void {
    this.dialogService.resolve(true);
  }

  onCancel(): void {
    this.dialogService.resolve(false);
  }
}
