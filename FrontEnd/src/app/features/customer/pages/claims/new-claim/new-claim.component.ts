import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { Router, RouterLink, ActivatedRoute } from '@angular/router';
import { CustomerClaimService } from '../../../services/customer-claim.service';
import { CustomerPolicyService } from '../../../services/customer-policy.service';
import { ToastService } from '../../../../../shared/components/toast/toast.service';
import { PolicyList } from '../../../../../shared/models/policy.model';

// ── Static config ─────────────────────────────────────────────────────────────

export const INCIDENT_TYPES: Record<string, string[]> = {
  Car:    ['Accident', 'Theft', 'Fire', 'Natural Disaster', 'Vandalism'],
  Health: ['Hospitalisation', 'Surgery', 'Emergency', 'Critical Illness', 'Accident Injury'],
  Home:   ['Fire', 'Flood', 'Theft', 'Structural Damage', 'Natural Disaster'],
};

export const REQUIRED_DOCS: Record<string, { label: string; required: boolean }[]> = {
  Car: [
    { label: 'Vehicle photos (damage)',  required: true  },
    { label: 'Repair invoice / estimate', required: true  },
    { label: 'FIR / Police report',       required: false },
    { label: 'Driving licence copy',      required: false },
  ],
  Health: [
    { label: 'Hospital bills',            required: true  },
    { label: 'Discharge summary',         required: true  },
    { label: 'Doctor prescriptions',      required: false },
    { label: 'Lab / diagnostic reports',  required: false },
  ],
  Home: [
    { label: 'Property damage photos',    required: true  },
    { label: 'Repair estimates',          required: true  },
    { label: 'Ownership proof',           required: true  },
    { label: 'FIR (if theft)',            required: false },
  ],
};

export const DESCRIPTION_PLACEHOLDERS: Record<string, string> = {
  Car:    'e.g. My car was rear-ended at a traffic signal on MG Road. The bumper and boot are damaged.',
  Health: 'e.g. I was admitted to Apollo Hospital on 12 May for an emergency appendectomy.',
  Home:   'e.g. Heavy rainfall caused flooding in the ground floor. Furniture and flooring are damaged.',
  '':     'Describe what happened in as much detail as possible...',
};

type Step = 1 | 2 | 3 | 4;

interface UploadedFile {
  file: File;
  name: string;
  size: number;
  type: string;
  progress: number;   // 0–100
  done: boolean;
  error: string;
}

@Component({
  selector: 'app-new-claim',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink, DatePipe],
  templateUrl: './new-claim.component.html',
  styleUrl: './new-claim.component.scss'
})
export class NewClaimComponent implements OnInit {

  // ── State ─────────────────────────────────────────────────────────────────
  currentStep: Step = 1;
  policies: PolicyList[] = [];
  loadingPolicies = true;
  submitting = false;
  submitError = '';

  // Created claim ID (set after Step 3 API call)
  createdClaimId = '';

  // Drag-over state for drop zone
  isDragOver = false;

  // Uploaded files list
  uploadedFiles: UploadedFile[] = [];

  // ── Forms ─────────────────────────────────────────────────────────────────
  step1Form: FormGroup;
  step2Form: FormGroup;

  constructor(
    private fb: FormBuilder,
    private claimService: CustomerClaimService,
    private policyService: CustomerPolicyService,
    private toast: ToastService,
    private router: Router,
    private route: ActivatedRoute,
    private cdr: ChangeDetectorRef
  ) {
    this.step1Form = this.fb.group({
      policyId:      ['', Validators.required],
      incidentDate:  ['', Validators.required],
      incidentType:  ['', Validators.required],
      description:   ['', [Validators.required, Validators.minLength(20)]],
    });

    this.step2Form = this.fb.group({
      claimAmount:   [null, [Validators.required, Validators.min(1)]],
      // Car-specific
      damageDesc:    [''],
      hasPoliceReport: [false],
      // Health-specific
      hospitalName:  [''],
      admissionDate: [''],
      dischargeDate: [''],
      // Home-specific
      damageType:    [''],
      propertyLoss:  [null],
    });
  }

  ngOnInit(): void {
    const prefilledId = this.route.snapshot.queryParamMap.get('policyId') ?? '';

    // Load policies and existing claims in parallel
    Promise.all([
      this.policyService.getMyPolicies().toPromise(),
      this.claimService.getMyClaims().toPromise()
    ]).then(([policies, claims]) => {
      // Find policy IDs that already have an active claim (not Rejected/Closed)
      const policiesWithActiveClaim = new Set(
        (claims ?? [])
          .filter(c => c.status !== 'Rejected' && c.status !== 'Closed')
          .map(c => c.policyId)
      );

      this.policies = (policies ?? [])
        .filter(p => (p.status === 'Active' || p.status === 'PendingPayment')
                  && !policiesWithActiveClaim.has(p.policyId));

      this.loadingPolicies = false;
      if (prefilledId) {
        this.step1Form.patchValue({ policyId: prefilledId });
      }
      this.cdr.detectChanges();
    }).catch(() => {
      this.loadingPolicies = false;
      this.cdr.detectChanges();
    });
  }

  // ── Computed helpers ──────────────────────────────────────────────────────

  get selectedPolicy(): PolicyList | null {
    const id = this.step1Form.value.policyId;
    return this.policies.find(p => p.policyId === id) ?? null;
  }

  get policyType(): string {
    return this.selectedPolicy?.policyType ?? '';
  }

  get incidentTypes(): string[] {
    return INCIDENT_TYPES[this.policyType] ?? [];
  }

  get requiredDocs(): { label: string; required: boolean }[] {
    return REQUIRED_DOCS[this.policyType] ?? [];
  }

  get descriptionPlaceholder(): string {
    return DESCRIPTION_PLACEHOLDERS[this.policyType] ?? DESCRIPTION_PLACEHOLDERS[''];
  }

  get steps() {
    return [
      { n: 1, label: 'Incident',  icon: 'crisis_alert'         },
      { n: 2, label: 'Details',   icon: 'receipt_long'         },
      { n: 3, label: 'Documents', icon: 'upload_file'          },
      { n: 4, label: 'Review',    icon: 'fact_check'           },
    ];
  }

  // ── Navigation ────────────────────────────────────────────────────────────

  goToStep(step: number): void {
    if (step < this.currentStep || (this.createdClaimId && step <= 4)) {
      this.currentStep = step as Step;
      this.cdr.detectChanges();
    }
  }

  nextStep(): void {
    if (this.currentStep === 1) {
      if (this.step1Form.invalid) { this.step1Form.markAllAsTouched(); return; }
      // If claim already created (editing from review), skip back to review
      if (this.createdClaimId) {
        this.currentStep = 4;
        window.scrollTo({ top: 0, behavior: 'smooth' });
        this.cdr.detectChanges();
        return;
      }
      this.currentStep = 2;
    } else if (this.currentStep === 2) {
      if (this.step2Form.get('claimAmount')!.invalid) {
        this.step2Form.get('claimAmount')!.markAsTouched();
        return;
      }
      // If claim already created (editing from review), skip back to review
      if (this.createdClaimId) {
        this.currentStep = 4;
        window.scrollTo({ top: 0, behavior: 'smooth' });
        this.cdr.detectChanges();
        return;
      }
      this.currentStep = 3;
    } else if (this.currentStep === 3) {
      // Create the claim then move to review
      this.createClaimAndProceed();
      return;
    }
    window.scrollTo({ top: 0, behavior: 'smooth' });
    this.cdr.detectChanges();
  }

  prevStep(): void {
    if (this.currentStep > 1) {
      this.currentStep = (this.currentStep - 1) as Step;
      window.scrollTo({ top: 0, behavior: 'smooth' });
      this.cdr.detectChanges();
    }
  }

  // ── Step 3: Create claim + upload docs ───────────────────────────────────

  private createClaimAndProceed(): void {
    const s1 = this.step1Form.value;
    const s2 = this.step2Form.value;

    // Build reason string from structured fields
    const reason = `${s1.incidentType} — ${new Date(s1.incidentDate).toLocaleDateString('en-IN', { day: 'numeric', month: 'long', year: 'numeric' })}`;

    // Build description combining all step 2 context
    let description = s1.description;
    if (this.policyType === 'Car' && s2.damageDesc) description += `\n\nDamage: ${s2.damageDesc}`;
    if (this.policyType === 'Health' && s2.hospitalName) description += `\n\nHospital: ${s2.hospitalName}`;
    if (this.policyType === 'Home' && s2.damageType) description += `\n\nDamage type: ${s2.damageType}`;

    this.submitting = true;
    this.cdr.detectChanges();

    this.claimService.initiateClaim({
      policyId:    s1.policyId,
      claimAmount: s2.claimAmount,
      reason,
      description,
    }).subscribe({
      next: async (res) => {
        const claimId = res?.data?.claimId ?? res?.data?.ClaimId ?? res?.claimId ?? res?.ClaimId;
        this.createdClaimId = claimId;

        // Upload all queued files
        if (this.uploadedFiles.length > 0 && claimId) {
          await this.uploadAllFiles(claimId);
        }

        this.submitting = false;
        this.currentStep = 4;
        window.scrollTo({ top: 0, behavior: 'smooth' });
        this.cdr.detectChanges();
      },
      error: (err) => {
        this.submitError = err?.error?.message || 'Failed to create claim. Please try again.';
        this.submitting = false;
        this.cdr.detectChanges();
      }
    });
  }

  private uploadAllFiles(claimId: string): Promise<void> {
    return new Promise(resolve => {
      let pending = this.uploadedFiles.filter(f => !f.done && !f.error).length;
      if (pending === 0) { resolve(); return; }

      this.uploadedFiles.forEach(uf => {
        if (uf.done || uf.error) return;
        this.claimService.uploadDocument(claimId, uf.file).subscribe({
          next: () => {
            uf.progress = 100;
            uf.done = true;
            this.cdr.detectChanges();
            if (--pending === 0) resolve();
          },
          error: () => {
            uf.error = 'Upload failed';
            this.cdr.detectChanges();
            if (--pending === 0) resolve();
          }
        });
      });
    });
  }

  // ── Step 4: Final submit ──────────────────────────────────────────────────

  finalSubmit(): void {
    if (!this.createdClaimId) return;

    // Backend requires at least one document — guard here with a clear message
    const successfulUploads = this.uploadedFiles.filter(f => f.done).length;
    if (successfulUploads === 0) {
      this.submitError = 'At least one document must be uploaded before submitting. Please go back to Step 3 and upload a supporting document.';
      this.cdr.detectChanges();
      return;
    }

    this.submitError = '';
    this.submitting = true;
    this.cdr.detectChanges();

    this.claimService.submitClaim(this.createdClaimId).subscribe({
      next: () => {
        this.toast.success('Claim submitted successfully! Our team will review it shortly.');
        this.router.navigate(['/customer/claims', this.createdClaimId]);
      },
      error: (err) => {
        this.submitError = err?.error?.message || 'Failed to submit claim.';
        this.submitting = false;
        this.cdr.detectChanges();
      }
    });
  }

  saveDraftAndExit(): void {
    // Claim is already created as Draft — just navigate away
    if (this.createdClaimId) {
      this.router.navigate(['/customer/claims', this.createdClaimId]);
    } else {
      this.router.navigate(['/customer/claims']);
    }
  }

  // ── File handling ─────────────────────────────────────────────────────────

  onDragOver(e: DragEvent): void {
    e.preventDefault();
    this.isDragOver = true;
  }

  onDragLeave(): void {
    this.isDragOver = false;
  }

  onDrop(e: DragEvent): void {
    e.preventDefault();
    this.isDragOver = false;
    const files = Array.from(e.dataTransfer?.files ?? []);
    files.forEach(f => this.addFile(f));
  }

  onFileInput(e: Event): void {
    const input = e.target as HTMLInputElement;
    Array.from(input.files ?? []).forEach(f => this.addFile(f));
    input.value = '';
  }

  private addFile(file: File): void {
    const allowed = ['application/pdf', 'image/jpeg', 'image/png', 'image/jpg'];
    const maxSize = 5 * 1024 * 1024;

    if (!allowed.includes(file.type)) {
      this.toast.error(`${file.name}: Only PDF, JPG, PNG allowed.`);
      return;
    }
    if (file.size > maxSize) {
      this.toast.error(`${file.name}: Exceeds 5 MB limit.`);
      return;
    }
    if (this.uploadedFiles.some(f => f.name === file.name)) {
      this.toast.error(`${file.name}: Already added.`);
      return;
    }

    this.uploadedFiles.push({ file, name: file.name, size: file.size, type: file.type, progress: 0, done: false, error: '' });
    this.cdr.detectChanges();
  }

  removeFile(index: number): void {
    this.uploadedFiles.splice(index, 1);
    this.cdr.detectChanges();
  }

  formatSize(bytes: number): string {
    if (bytes < 1024) return bytes + ' B';
    if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(1) + ' KB';
    return (bytes / (1024 * 1024)).toFixed(1) + ' MB';
  }

  getFileIcon(type: string): string {
    if (type === 'application/pdf') return 'picture_as_pdf';
    if (type.startsWith('image/')) return 'image';
    return 'insert_drive_file';
  }

  // ── Misc helpers ──────────────────────────────────────────────────────────

  getPolicyLabel(p: PolicyList): string {
    return `${p.policyType} Insurance — ${p.policyId.substring(0, 8).toUpperCase()}`;
  }

  get hasSuccessfulUploads(): boolean {
    return this.uploadedFiles.some(f => f.done);
  }

  get s1() { return this.step1Form.controls; }
  get s2() { return this.step2Form.controls; }

  get today(): string {
    return new Date().toISOString().split('T')[0];
  }
}
