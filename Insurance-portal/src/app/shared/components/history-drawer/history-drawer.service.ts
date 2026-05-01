import { Injectable } from '@angular/core';
import { Subject } from 'rxjs';
import { PolicyList } from '../../models/policy.model';

export interface PaymentRecord {
  paymentId: string;
  amount: number;
  paymentDate: string;
  status: string;
  transactionId: string;
}

export interface DrawerState {
  open: boolean;
  policy: PolicyList | null;
  records: PaymentRecord[];
  loading: boolean;
  error: string;
}

@Injectable({ providedIn: 'root' })
export class HistoryDrawerService {
  readonly state$ = new Subject<DrawerState>();

  private current: DrawerState = {
    open: false, policy: null, records: [], loading: false, error: ''
  };

  open(policy: PolicyList): void {
    this.current = { open: true, policy, records: [], loading: true, error: '' };
    this.state$.next({ ...this.current });
  }

  setRecords(records: PaymentRecord[]): void {
    this.current = { ...this.current, records, loading: false, error: '' };
    this.state$.next({ ...this.current });
  }

  setError(error: string): void {
    this.current = { ...this.current, loading: false, error };
    this.state$.next({ ...this.current });
  }

  close(): void {
    this.current = { open: false, policy: null, records: [], loading: false, error: '' };
    this.state$.next({ ...this.current });
  }
}
