import { Component, OnInit, OnDestroy, ChangeDetectionStrategy, ChangeDetectorRef } from '@angular/core';
import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { Subscription } from 'rxjs';
import { HistoryDrawerService, DrawerState, PaymentRecord } from './history-drawer.service';
import { PolicyList } from '../../models/policy.model';

@Component({
  selector: 'app-history-drawer',
  standalone: true,
  imports: [CommonModule, CurrencyPipe, DatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <!-- Overlay -->
    <div class="hd-overlay" [class.open]="state.open" (click)="svc.close()"></div>

    <!-- Drawer -->
    <aside class="hd-drawer" [class.open]="state.open" role="dialog" aria-label="Payment history">

      <!-- Header -->
      <div class="hd-header">
        <div class="hd-title-group">
          <span class="material-symbols-outlined hd-icon">receipt_long</span>
          <div>
            <h2 class="hd-title">Payment History</h2>
            <p class="hd-sub" *ngIf="state.policy">
              {{ state.policy.policyType }} · {{ shortId(state.policy.policyId) }}
            </p>
          </div>
        </div>
        <button class="hd-close" (click)="svc.close()" aria-label="Close">
          <span class="material-symbols-outlined">close</span>
        </button>
      </div>

      <!-- Summary strip -->
      <div class="hd-summary" *ngIf="state.policy">
        <div class="hds-item">
          <span class="hds-label">Total Premium</span>
          <span class="hds-val">{{ state.policy.totalPremium | currency:'INR':'symbol':'1.0-0' }}</span>
        </div>
        <div class="hds-divider"></div>
        <div class="hds-item">
          <span class="hds-label">Paid</span>
          <span class="hds-val paid-col">{{ state.policy.paidAmount | currency:'INR':'symbol':'1.0-0' }}</span>
        </div>
        <div class="hds-divider"></div>
        <div class="hds-item">
          <span class="hds-label">Remaining</span>
          <span class="hds-val" [ngClass]="state.policy.remainingAmount > 0 ? 'due-col' : 'paid-col'">
            {{ state.policy.remainingAmount | currency:'INR':'symbol':'1.0-0' }}
          </span>
        </div>
      </div>

      <!-- Loading -->
      <div class="hd-loading" *ngIf="state.loading">
        <div class="hd-sk-row" *ngFor="let i of [1,2,3]">
          <div class="hd-sk w-28"></div>
          <div class="hd-sk w-20"></div>
          <div class="hd-sk w-32"></div>
        </div>
      </div>

      <!-- Error -->
      <div class="hd-empty" *ngIf="!state.loading && state.error">
        <span class="material-symbols-outlined">error_outline</span>
        <p>{{ state.error }}</p>
      </div>

      <!-- Empty -->
      <div class="hd-empty" *ngIf="!state.loading && !state.error && state.records.length === 0">
        <span class="material-symbols-outlined">receipt_long</span>
        <p>No payments recorded yet</p>
      </div>

      <!-- Records -->
      <div class="hd-records" *ngIf="!state.loading && !state.error && state.records.length > 0">
        <div class="hd-record" *ngFor="let r of state.records">
          <div class="hdr-left">
            <span class="hdr-icon">
              <span class="material-symbols-outlined">payments</span>
            </span>
            <div>
              <p class="hdr-date">{{ r.paymentDate | date:'MMM d, y' }}</p>
              <p class="hdr-txn">
                {{ r.transactionId | slice:0:14 }}...
                <button class="hdr-copy" (click)="copyTxn(r.transactionId)" title="Copy transaction ID">
                  <span class="material-symbols-outlined">
                    {{ copiedTxn === r.transactionId ? 'check' : 'content_copy' }}
                  </span>
                </button>
              </p>
            </div>
          </div>
          <div class="hdr-right">
            <span class="hdr-amount">{{ r.amount | currency:'INR':'symbol':'1.0-0' }}</span>
            <span class="hdr-status"
                  [ngClass]="r.status === 'Success' ? 'st-success' : 'st-pending'">
              {{ r.status }}
            </span>
          </div>
        </div>

        <!-- Total -->
        <div class="hd-total">
          <span>Total Paid</span>
          <span class="paid-col">{{ total() | currency:'INR':'symbol':'1.0-0' }}</span>
        </div>
      </div>

    </aside>
  `,
  styles: [`
    /* Overlay */
    .hd-overlay {
      position: fixed; inset: 0;
      background: transparent;
      z-index: 400;
      pointer-events: none;
      transition: background 0.3s;
      &.open { background: rgba(0,0,0,0.55); pointer-events: all; }
    }

    /* Drawer */
    .hd-drawer {
      position: fixed; top: 0; right: 0;
      height: 100vh; width: 420px; max-width: 100vw;
      background: #1e1f26;
      border-left: 1px solid #2a2d36;
      z-index: 401;
      display: flex; flex-direction: column;
      transform: translateX(100%);
      transition: transform 0.3s cubic-bezier(0.4,0,0.2,1);
      overflow: hidden;
      &.open { transform: translateX(0); }
      @media (max-width: 480px) { width: 100vw; }
    }

    /* Header */
    .hd-header {
      display: flex; align-items: center; justify-content: space-between;
      padding: 1.25rem 1.5rem;
      border-bottom: 1px solid #2a2d36;
      background: #282a30; flex-shrink: 0;
    }
    .hd-title-group { display: flex; align-items: center; gap: 0.75rem; }
    .hd-icon { font-size: 1.4rem !important; color: #c4c0ff; }
    .hd-title { font-size: 1rem; font-weight: 700; color: #e2e2eb; margin: 0 0 0.1rem; }
    .hd-sub { font-size: 0.75rem; color: #64748b; margin: 0; font-family: 'Courier New', monospace; }
    .hd-close {
      background: transparent; border: none; color: #64748b;
      cursor: pointer; padding: 0.3rem; border-radius: 6px;
      display: flex; align-items: center; transition: color 0.15s, background 0.15s;
      &:hover { color: #e2e2eb; background: rgba(255,255,255,0.06); }
      .material-symbols-outlined { font-size: 1.3rem; }
    }

    /* Summary */
    .hd-summary {
      display: flex; align-items: center;
      padding: 1rem 1.5rem;
      background: rgba(91,78,248,0.06);
      border-bottom: 1px solid #2a2d36;
      flex-shrink: 0;
    }
    .hds-item { flex: 1; display: flex; flex-direction: column; gap: 0.2rem; text-align: center; }
    .hds-label { font-size: 0.65rem; font-weight: 700; letter-spacing: 0.07em; text-transform: uppercase; color: #64748b; }
    .hds-val { font-size: 1rem; font-weight: 700; color: #e2e2eb; }
    .hds-divider { width: 1px; height: 36px; background: #2a2d36; flex-shrink: 0; }
    .paid-col { color: #4ade80; }
    .due-col  { color: #f87171; }

    /* Loading */
    .hd-loading { display: flex; flex-direction: column; gap: 0.75rem; padding: 1.25rem 1.5rem; }
    .hd-sk-row  { display: flex; gap: 1rem; align-items: center; }
    .hd-sk {
      height: 12px; border-radius: 4px;
      background: linear-gradient(90deg, #282a30 25%, #2a2d36 50%, #282a30 75%);
      background-size: 200% 100%;
      animation: hdShimmer 1.4s infinite;
      &.w-20 { width: 80px; } &.w-28 { width: 112px; } &.w-32 { width: 128px; }
    }
    @keyframes hdShimmer { 0% { background-position: 200% 0; } 100% { background-position: -200% 0; } }

    /* Empty / Error */
    .hd-empty {
      display: flex; flex-direction: column; align-items: center;
      gap: 0.5rem; padding: 3rem 1.5rem; text-align: center;
      .material-symbols-outlined { font-size: 2.5rem; color: #2a2d36; }
      p { font-size: 0.875rem; color: #64748b; margin: 0; }
    }

    /* Records */
    .hd-records {
      flex: 1; overflow-y: auto; display: flex; flex-direction: column;
      &::-webkit-scrollbar { width: 4px; }
      &::-webkit-scrollbar-track { background: transparent; }
      &::-webkit-scrollbar-thumb { background: #2a2d36; border-radius: 2px; }
    }
    .hd-record {
      display: flex; align-items: center; justify-content: space-between;
      padding: 1rem 1.5rem;
      border-bottom: 1px solid rgba(42,45,54,0.6);
      gap: 0.75rem; transition: background 0.12s;
      &:hover { background: #282a30; }
    }
    .hdr-left { display: flex; align-items: center; gap: 0.75rem; min-width: 0; }
    .hdr-icon {
      width: 36px; height: 36px; border-radius: 10px;
      background: rgba(91,78,248,0.1);
      display: flex; align-items: center; justify-content: center; flex-shrink: 0;
      .material-symbols-outlined { font-size: 1.1rem; color: #c4c0ff; }
    }
    .hdr-date { font-size: 0.85rem; font-weight: 600; color: #e2e2eb; margin: 0 0 0.2rem; }
    .hdr-txn {
      display: flex; align-items: center; gap: 0.3rem;
      font-size: 0.72rem; color: #64748b;
      font-family: 'Courier New', monospace; margin: 0;
    }
    .hdr-copy {
      background: transparent; border: none; color: #64748b;
      cursor: pointer; padding: 0; display: inline-flex; align-items: center;
      transition: color 0.15s;
      &:hover { color: #c4c0ff; }
      .material-symbols-outlined { font-size: 0.85rem; }
    }
    .hdr-right { display: flex; flex-direction: column; align-items: flex-end; gap: 0.25rem; flex-shrink: 0; }
    .hdr-amount { font-size: 0.95rem; font-weight: 700; color: #4ade80; }
    .hdr-status {
      font-size: 0.65rem; font-weight: 700; letter-spacing: 0.05em;
      text-transform: uppercase; padding: 0.15rem 0.5rem; border-radius: 999px;
      &.st-success { background: rgba(74,222,128,0.1); color: #4ade80; }
      &.st-pending { background: rgba(250,204,21,0.1);  color: #facc15; }
    }
    .hd-total {
      display: flex; justify-content: space-between; align-items: center;
      padding: 1rem 1.5rem;
      background: #282a30; border-top: 1px solid #2a2d36;
      font-size: 0.875rem; font-weight: 700; color: #e2e2eb;
      flex-shrink: 0; margin-top: auto;
    }

    .material-symbols-outlined {
      font-family: 'Material Symbols Outlined';
      font-weight: normal; font-style: normal; font-size: 1.25rem;
      line-height: 1; letter-spacing: normal; text-transform: none;
      display: inline-block; white-space: nowrap; word-wrap: normal;
      direction: ltr; -webkit-font-smoothing: antialiased;
    }
  `]
})
export class HistoryDrawerComponent implements OnInit, OnDestroy {
  state: DrawerState = { open: false, policy: null, records: [], loading: false, error: '' };
  copiedTxn: string | null = null;

  private sub!: Subscription;

  constructor(public svc: HistoryDrawerService, private cdr: ChangeDetectorRef) {}

  ngOnInit(): void {
    this.sub = this.svc.state$.subscribe(state => {
      this.state = state;
      this.cdr.detectChanges();
    });
  }

  ngOnDestroy(): void { this.sub?.unsubscribe(); }

  total(): number {
    return this.state.records.reduce((s, r) => s + r.amount, 0);
  }

  copyTxn(txnId: string): void {
    navigator.clipboard.writeText(txnId).then(() => {
      this.copiedTxn = txnId;
      this.cdr.detectChanges();
      setTimeout(() => { this.copiedTxn = null; this.cdr.detectChanges(); }, 2000);
    });
  }

  shortId(id: string): string {
    return id.substring(0, 8).toUpperCase();
  }
}
