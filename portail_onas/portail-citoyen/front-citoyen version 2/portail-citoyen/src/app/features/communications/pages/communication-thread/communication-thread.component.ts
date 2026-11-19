import { Component, OnInit, inject, signal, DestroyRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { TranslateModule } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { DialogModule } from 'primeng/dialog';
import { TextareaModule } from 'primeng/textarea';
import { MessageService } from 'primeng/api';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs/operators';
import { PageHeaderComponent } from '../../../../shared/components/page-header.component';
import { CommunicationService } from '../../services/communication.service';
import { LanguageService } from '../../../../core/services/language.service';
import { LoaderStore } from '../../../../core/ui/loader.store';
import { PaiementDevisService } from '../../../../features/branchement/paiement-devis/services/paiement-devis.service';
import { UnifiedNotificationStore } from '../../../notifications/store/unified-notification.store';
import { 
  CommunicationThread, 
  CommunicationMessage, 
  CommunicationAttachment 
} from '../../models/communication.models';

@Component({
  selector: 'app-communication-thread',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterModule,
    TranslateModule,
    ButtonModule,
    TagModule,
    TooltipModule,
    DialogModule,
    TextareaModule,
    PageHeaderComponent
  ],
  template: `
    <div class="flex flex-col gap-8 p-6 lg:p-10 animate-fadein max-w-[1200px] mx-auto min-h-screen" [dir]="languageService.isCurrent('ar') ? 'rtl' : 'ltr'">
      
      <!-- Back Link & Header -->
      <div class="flex flex-col gap-4">
        <div>
          <a [routerLink]="['/notifications']" class="inline-flex items-center gap-2 text-xs font-bold text-onas-text-muted hover:text-onas-primary transition-colors cursor-pointer">
            <i class="pi pi-arrow-left" [class.rtl:rotate-180]="languageService.isCurrent('ar')"></i>
            <span>{{ 'communications.back' | translate }}</span>
          </a>
        </div>

        <app-page-header 
          [title]="'communications.thread.title' | translate" 
          [subtitle]="thread()?.subject || ''">
          <div actions class="flex items-center gap-3" *ngIf="thread() as t">
            <!-- Target request number -->
            <span class="px-3 py-1.5 bg-onas-ui-hover rounded-xl text-xs font-bold text-onas-text-title border border-onas-border-subtle/50">
              {{ 'communications.reference' | translate }}: {{ t.targetReference }}
            </span>
            <!-- Tag Status -->
            <p-tag 
              [severity]="getStatusSeverity(t.status)" 
              [value]="'communications.status.' + t.status | translate" 
              [styleClass]="getStatusStyleClass(t.status)">
            </p-tag>
          </div>
        </app-page-header>
      </div>

      <!-- Main Thread Container -->
      <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card overflow-hidden flex flex-col transition-all hover:shadow-lg">
        
        <!-- Conversation Body: Scrollable Timeline -->
        <div class="p-6 md:p-8 flex flex-col gap-6 max-h-[600px] overflow-y-auto min-h-[300px] bg-onas-bg-soft/10">
          
          <ng-container *ngIf="thread() as t; else noThread">
            <div 
              *ngFor="let msg of t.messages" 
              [class.items-start]="msg.senderType === 'AGENT'"
              [class.items-end]="msg.senderType === 'CITIZEN'"
              class="flex flex-col gap-1 w-full">
              
              <!-- Sender metadata -->
              <div class="flex items-center gap-2 text-[10px] font-bold text-onas-text-muted">
                <span>{{ msg.senderType === 'AGENT' ? ('communications.onas' | translate) : ('communications.you' | translate) }}</span>
                <span class="w-1 h-1 rounded-full bg-onas-border-subtle"></span>
                <span>{{ msg.createdAtUtc | date:'dd/MM/yyyy HH:mm' }}</span>
                <ng-container *ngIf="msg.isEdited">
                  <span class="w-1 h-1 rounded-full bg-onas-border-subtle"></span>
                  <span class="italic text-[10px] font-bold text-onas-text-muted">
                    {{ 'communications.edited' | translate }} {{ msg.editedAtUtc | date:'dd/MM/yyyy HH:mm' }}
                  </span>
                </ng-container>
              </div>

              <!-- Chat Message Bubble -->
              <div 
                [class.bg-onas-ui-hover]="msg.senderType === 'AGENT'"
                [class.text-onas-text-title]="msg.senderType === 'AGENT'"
                [class.border-l-4]="msg.senderType === 'AGENT' && !languageService.isCurrent('ar')"
                [class.border-r-4]="msg.senderType === 'AGENT' && languageService.isCurrent('ar')"
                [class.border-onas-primary]="msg.senderType === 'AGENT'"
                
                [class.bg-onas-primary]="msg.senderType === 'CITIZEN'"
                [class.text-white]="msg.senderType === 'CITIZEN'"
                [class.border-r-4]="msg.senderType === 'CITIZEN' && !languageService.isCurrent('ar')"
                [class.border-l-4]="msg.senderType === 'CITIZEN' && languageService.isCurrent('ar')"
                [class.border-onas-accent]="msg.senderType === 'CITIZEN'"
                class="max-w-[85%] rounded-2xl px-5 py-3 text-xs leading-relaxed font-semibold whitespace-pre-line shadow-sm border border-onas-border-subtle/10">
                {{ msg.body }}

                <!-- Message Attachments -->
                <div 
                  *ngIf="msg.attachments && msg.attachments.length > 0"
                  class="mt-3 pt-3 border-t border-current/20 flex flex-col gap-2">
                  <div 
                    *ngFor="let att of msg.attachments"
                    class="flex items-center justify-between gap-4 p-2 rounded-xl bg-black/10 text-xs">
                    <div class="flex items-center gap-2 overflow-hidden">
                      <i class="pi pi-file text-sm shrink-0"></i>
                      <div class="flex flex-col min-w-0">
                        <span class="font-bold truncate">{{ att.fileName }}</span>
                        <span class="text-[9px] opacity-75">{{ formatFileSize(att.size) }}</span>
                      </div>
                    </div>
                    <div class="flex gap-1.5 shrink-0">
                      <p-button 
                        icon="pi pi-eye" 
                        [text]="true"
                        [pTooltip]="'communications.view' | translate"
                        (onClick)="viewFile(att)"
                        styleClass="rounded-lg w-8 h-8 p-0 text-current hover:bg-white/10">
                      </p-button>
                      <p-button 
                        icon="pi pi-download" 
                        [text]="true"
                        [pTooltip]="'communications.download' | translate"
                        (onClick)="downloadFile(att)"
                        styleClass="rounded-lg w-8 h-8 p-0 text-current hover:bg-white/10">
                      </p-button>
                    </div>
                  </div>
                </div>
              </div>
            </div>
          </ng-container>

          <ng-template #noThread>
            <div class="flex flex-col items-center justify-center py-8">
              <i class="pi pi-spin pi-spinner text-3xl text-onas-primary mb-2"></i>
              <span class="text-xs text-onas-text-muted font-bold">Chargement de l'échange...</span>
            </div>
          </ng-template>
        </div>

        <!-- Response Panel Footer -->
        <div 
          *ngIf="thread() as t"
          class="p-6 md:p-8 border-t border-onas-border-card bg-onas-bg-card flex flex-col gap-4">
          
          <!-- CLOSED State message -->
          <div 
            *ngIf="t.status === 'CLOSED'"
            class="p-4 bg-rose-500/10 rounded-xl text-center text-xs font-bold text-rose-600 dark:text-rose-400 border border-rose-500/20">
            <i class="pi pi-lock mr-2 rtl:ml-2"></i>
            {{ 'communications.closed' | translate }}
          </div>

          <!-- Active form for TEXT / ATTACHMENT replies -->
          <div *ngIf="t.status !== 'CLOSED'" class="flex flex-col gap-4">
            
            <!-- Type-specific help banner -->
            <div 
              *ngIf="t.type === 'ATTACHMENT'"
              class="p-3 bg-onas-primary/5 border border-onas-primary/10 rounded-xl text-xs text-onas-text-body font-semibold flex items-center gap-2">
              <i class="pi pi-info-circle text-onas-primary"></i>
              <span>{{ 'notifications.upload_documents' | translate }} autorisé pour cette demande de justificatifs.</span>
            </div>

            <!-- PAYMENT context helper -->
            <div 
              *ngIf="t.type === 'PAYMENT' && t.paymentContext"
              class="p-5 bg-blue-500/5 border border-blue-500/10 rounded-2xl flex flex-col gap-4 text-start">
              <div class="flex items-center gap-3">
                <div class="w-10 h-10 rounded-full bg-blue-500/10 text-blue-600 flex items-center justify-center text-lg">
                  <i class="pi pi-credit-card"></i>
                </div>
                <div class="flex flex-col gap-0.5 min-w-0">
                  <span class="text-xs font-black text-onas-text-title">Règlement de devis requis</span>
                  <span class="text-[10px] text-onas-text-muted">Référence demande : {{ t.targetReference }}</span>
                </div>
                
                <!-- Status of payment -->
                <div class="ms-auto">
                  <span 
                    [class.bg-amber-500/10]="t.paymentContext.paymentState === 'WAITING_PAYMENT'"
                    [class.text-amber-600]="t.paymentContext.paymentState === 'WAITING_PAYMENT'"
                    [class.border-amber-500/20]="t.paymentContext.paymentState === 'WAITING_PAYMENT'"
                    [class.bg-emerald-500/10]="t.paymentContext.paymentState === 'PAID'"
                    [class.text-emerald-600]="t.paymentContext.paymentState === 'PAID'"
                    [class.border-emerald-500/20]="t.paymentContext.paymentState === 'PAID'"
                    [class.bg-rose-500/10]="t.paymentContext.paymentState === 'FAILED'"
                    [class.text-rose-600]="t.paymentContext.paymentState === 'FAILED'"
                    [class.border-rose-500/20]="t.paymentContext.paymentState === 'FAILED'"
                    class="px-2.5 py-1 text-[9px] font-black uppercase tracking-wider rounded-lg border">
                    {{ t.paymentContext.paymentState === 'WAITING_PAYMENT' ? 'En attente de paiement' : (t.paymentContext.paymentState === 'PAID' ? 'Payé' : 'Échoué') }}
                  </span>
                </div>
              </div>

              <!-- Quote details section -->
              <div class="p-3.5 bg-onas-bg-card rounded-xl border border-onas-border-subtle/40 flex justify-between items-center text-xs" *ngIf="quoteDetails() as q">
                <div class="flex flex-col gap-0.5">
                  <span class="font-bold text-onas-text-title">
                    {{ q.type === 'FULL_WORKS' ? 'Devis complet ONAS' : 'Devis assistance technique' }}
                  </span>
                  <span class="text-[10px] text-onas-text-muted" *ngIf="q.expiresAt">
                    Expire le : {{ q.expiresAt | date:'dd/MM/yyyy' }}
                  </span>
                </div>
                <div class="text-end">
                  <span class="font-black text-onas-primary text-sm">{{ q.amount | number:'1.3-3' }} {{ q.currency }}</span>
                </div>
              </div>

              <!-- Pay Quote Button -->
              <div class="flex justify-end" *ngIf="t.paymentContext.paymentState !== 'PAID'">
                <p-button 
                  [label]="'Payer le devis'" 
                  icon="pi pi-credit-card"
                  severity="primary"
                  [raised]="true"
                  [routerLink]="['/branchement/paiement', t.paymentContext.demandeId]"
                  styleClass="rounded-xl font-bold text-xs px-6 py-2.5">
                </p-button>
              </div>
            </div>

            <!-- Message reply text -->
            <div class="flex flex-col gap-2">
              <label for="reply_body" class="text-[11px] font-bold text-onas-text-title">{{ 'communications.reply' | translate }} *</label>
              <textarea 
                id="reply_body"
                pTextarea
                [rows]="4"
                [(ngModel)]="replyText"
                [placeholder]="'communications.replyPlaceholder' | translate"
                class="rounded-xl border border-onas-border-card p-4 text-xs font-semibold text-onas-text-body bg-onas-bg-card resize-none min-h-[100px] w-full"
              ></textarea>
            </div>

            <!-- Upload files list (only for ATTACHMENT type) -->
            <div class="flex flex-col gap-2" *ngIf="t.type === 'ATTACHMENT'">
              <label class="text-[11px] font-bold text-onas-text-title">{{ 'communications.attachments' | translate }}</label>
              
              <!-- Hidden input file -->
              <input 
                type="file" 
                (change)="onFileSelected($event)" 
                multiple 
                accept=".pdf,.png,.jpg,.jpeg" 
                class="hidden" 
                #fileInput
              />

              <div class="flex flex-wrap gap-3">
                <p-button 
                  [label]="'communications.addFile' | translate" 
                  icon="pi pi-plus" 
                  [outlined]="true"
                  severity="secondary"
                  (onClick)="fileInput.click()"
                  styleClass="rounded-xl text-xs font-bold px-4 py-2 border border-onas-border-card">
                </p-button>

                <div 
                  *ngIf="selectedFiles().length === 0"
                  class="text-[10px] text-onas-text-muted font-medium flex items-center">
                  (PDF, PNG, JPG, JPEG jusqu'à 5 Mo)
                </div>
              </div>

              <!-- List of selected files -->
              <div class="flex flex-col gap-2 mt-2" *ngIf="selectedFiles().length > 0">
                <div 
                  *ngFor="let file of selectedFiles(); let idx = index"
                  class="flex items-center justify-between gap-4 p-2.5 rounded-xl border border-onas-border-card bg-onas-bg-soft/30 max-w-[400px]">
                  <div class="flex items-center gap-2 overflow-hidden text-xs font-semibold text-onas-text-title">
                    <i class="pi pi-file text-sm text-onas-text-muted"></i>
                    <span class="truncate">{{ file.name }}</span>
                    <span class="text-[10px] text-onas-text-muted font-medium">({{ formatFileSize(file.size) }})</span>
                  </div>
                  <p-button 
                    icon="pi pi-times" 
                    [text]="true"
                    severity="danger"
                    (onClick)="removeFile(idx)"
                    styleClass="rounded-xl w-7 h-7 p-0 hover:bg-rose-500/10">
                  </p-button>
                </div>
              </div>
            </div>

            <!-- Submit action -->
            <div class="flex justify-end pt-2">
              <p-button 
                [label]="'communications.send' | translate" 
                icon="pi pi-send"
                severity="primary"
                [raised]="true"
                [disabled]="!isReplyFormValid() || submitting()"
                (onClick)="sendResponse()"
                styleClass="rounded-xl font-bold text-xs px-6 py-2.5">
              </p-button>
            </div>

          </div>
        </div>

      </div>
    </div>

    <!-- Reusable Secure preview dialog -->
    <p-dialog 
      [(visible)]="previewVisible" 
      [header]="previewName" 
      [modal]="true" 
      [style]="{ width: '70vw', height: '80vh' }"
      [breakpoints]="{ '960px': '90vw', '640px': '95vw' }" 
      [maximizable]="true" 
      [draggable]="false" 
      [resizable]="false"
      [appendTo]="'body'"
      (onHide)="closePreview()"
      styleClass="rounded-2xl overflow-hidden shadow-2xl font-sans">
      
      <div class="w-full h-full flex flex-col bg-slate-50 dark:bg-zinc-950 p-4">
        <ng-container *ngIf="previewUrl">
          <iframe 
            *ngIf="previewType === 'pdf'" 
            [src]="previewUrl" 
            class="w-full h-full border-0 rounded-xl bg-white shadow-inner">
          </iframe>
          <div 
            *ngIf="previewType === 'image'" 
            class="w-full h-full flex items-center justify-center overflow-auto bg-white rounded-xl shadow-inner border p-4">
            <img [src]="previewUrl" class="max-w-full max-h-full object-contain rounded-lg" />
          </div>
        </ng-container>
      </div>
    </p-dialog>
  `
})
export class CommunicationThreadComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private commService = inject(CommunicationService);
  protected languageService = inject(LanguageService);
  private messageService = inject(MessageService);
  private loaderStore = inject(LoaderStore);
  private sanitizer = inject(DomSanitizer);
  private destroyRef = inject(DestroyRef);
  private devisService = inject(PaiementDevisService);
  private notificationStore = inject(UnifiedNotificationStore);

  readonly thread = signal<CommunicationThread | null>(null);
  readonly loading = signal<boolean>(false);
  readonly submitting = signal<boolean>(false);
  readonly quoteDetails = signal<any | null>(null);

  replyText = '';
  readonly selectedFiles = signal<File[]>([]);

  // Preview Dialog states
  previewVisible = false;
  previewName = '';
  previewType: 'pdf' | 'image' = 'pdf';
  previewUrl: SafeResourceUrl | null = null;
  private rawPreviewUrl = '';

  ngOnInit() {
    this.route.paramMap
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((params) => {
        const id = params.get('id');
        if (id) {
          this.loadThread(id);
        } else {
          this.router.navigate(['/notifications']);
        }
      });
  }

  loadThread(id: string) {
    this.loading.set(true);
    this.loaderStore.start();
    this.quoteDetails.set(null);

    this.commService.getThread(id)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.loading.set(false);
          this.loaderStore.stop();
        })
      )
      .subscribe({
        next: (data) => {
          this.thread.set(data);
          if (data && data.type === 'PAYMENT' && data.paymentContext && data.paymentContext.demandeId) {
            this.loadQuoteDetails(data.paymentContext.demandeId, data.paymentContext.quoteId);
          }
          // Re-fetch counts and message center items since backend marked them read
          this.notificationStore.loadUnreadCount();
        },
        error: (err) => {
          this.messageService.add({
            severity: 'error',
            summary: 'Erreur',
            detail: 'Impossible de charger la conversation ou vous n\'avez pas accès à ce dossier.'
          });
          this.router.navigate(['/notifications']);
        }
      });
  }

  onFileSelected(event: any) {
    const filesList: FileList = event.target.files;
    if (!filesList || filesList.length === 0) return;

    const allowedExtensions = ['.pdf', '.png', '.jpg', '.jpeg'];
    const maxSizeBytes = 5 * 1024 * 1024; // 5 MB
    const newFiles: File[] = [];

    for (let i = 0; i < filesList.length; i++) {
      const file = filesList[i];
      const ext = file.name.substring(file.name.lastIndexOf('.')).toLowerCase();

      if (!allowedExtensions.includes(ext)) {
        this.messageService.add({
          severity: 'error',
          summary: 'Fichier non supporté',
          detail: `Le format de "${file.name}" n'est pas autorisé. Utilisez PDF, PNG, JPG, JPEG.`
        });
        continue;
      }

      if (file.size > maxSizeBytes) {
        this.messageService.add({
          severity: 'error',
          summary: 'Fichier trop volumineux',
          detail: `Le fichier "${file.name}" dépasse la limite autorisée de 5 Mo.`
        });
        continue;
      }

      newFiles.push(file);
    }

    if (newFiles.length > 0) {
      this.selectedFiles.update(files => [...files, ...newFiles]);
    }
  }

  removeFile(index: number) {
    this.selectedFiles.update(files => files.filter((_, idx) => idx !== index));
  }

  isReplyFormValid(): boolean {
    const threadData = this.thread();
    if (!threadData) return false;

    const textValid = this.replyText.trim().length > 0;
    const filesValid = this.selectedFiles().length > 0;

    if (threadData.type === 'ATTACHMENT') {
      return textValid || filesValid;
    }

    return textValid;
  }

  sendResponse() {
    const threadData = this.thread();
    if (!threadData || !this.isReplyFormValid()) return;

    this.submitting.set(true);
    this.loaderStore.start();

    this.commService.reply(threadData.id, this.replyText.trim(), this.selectedFiles())
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.submitting.set(false);
          this.loaderStore.stop();
        })
      )
      .subscribe({
        next: () => {
          this.messageService.add({
            severity: 'success',
            summary: 'Réponse transmise',
            detail: 'Votre réponse a été envoyée avec succès.'
          });
          this.replyText = '';
          this.selectedFiles.set([]);
          this.loadThread(threadData.id);
        },
        error: (err) => {
          this.messageService.add({
            severity: 'error',
            summary: 'Erreur',
            detail: err?.error?.message || 'Impossible d\'envoyer le message.'
          });
        }
      });
  }

  getStatusSeverity(status: string): 'success' | 'warn' | 'danger' | 'info' | undefined {
    switch (status) {
      case 'SENT':
        return 'info';
      case 'READ':
        return 'secondary' as any;
      case 'RESPONDED':
        return 'warn';
      case 'CLOSED':
        return 'success';
      default:
        return 'info';
    }
  }

  getStatusStyleClass(status: string): string {
    const base = 'rounded-full px-3 py-1 font-bold uppercase text-[9px] tracking-wider shadow-sm';
    switch (status) {
      case 'SENT':
        return `${base} bg-blue-500/10 text-blue-600 border border-blue-500/20`;
      case 'READ':
        return `${base} bg-slate-500/10 text-slate-600 border border-slate-500/20`;
      case 'RESPONDED':
        return `${base} bg-amber-500 text-white border border-amber-600`;
      case 'CLOSED':
        return `${base} bg-emerald-500/10 text-emerald-600 border border-emerald-500/20`;
      default:
        return base;
    }
  }

  downloadFile(attachment: CommunicationAttachment) {
    const threadData = this.thread();
    if (!threadData) return;

    this.commService.downloadAttachment(threadData.id, attachment.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          const blob = res.body;
          if (blob) {
            const url = window.URL.createObjectURL(blob);
            const a = document.createElement('a');
            a.href = url;
            a.download = attachment.fileName;
            document.body.appendChild(a);
            a.click();
            document.body.removeChild(a);
            window.URL.revokeObjectURL(url);
          }
        },
        error: () => {
          this.messageService.add({
            severity: 'error',
            summary: 'Erreur',
            detail: 'Le téléchargement de la pièce jointe a échoué.'
          });
        }
      });
  }

  viewFile(attachment: CommunicationAttachment) {
    const threadData = this.thread();
    if (!threadData) return;

    this.previewName = attachment.fileName;
    
    const ext = attachment.fileName.substring(attachment.fileName.lastIndexOf('.')).toLowerCase();
    const isImage = ['.png', '.jpg', '.jpeg'].includes(ext);
    this.previewType = isImage ? 'image' : 'pdf';
    this.previewVisible = true;
    this.previewUrl = null;

    this.loaderStore.start();
    this.commService.downloadAttachment(threadData.id, attachment.id)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loaderStore.stop())
      )
      .subscribe({
        next: (res) => {
          const blob = res.body;
          if (blob && blob.size > 0) {
            this.rawPreviewUrl = window.URL.createObjectURL(blob);
            this.previewUrl = this.sanitizer.bypassSecurityTrustResourceUrl(this.rawPreviewUrl);
          } else {
            this.messageService.add({
              severity: 'error',
              summary: 'Aperçu impossible',
              detail: 'Fichier vide ou corrompu.'
            });
            this.previewVisible = false;
          }
        },
        error: () => {
          this.messageService.add({
            severity: 'error',
            summary: 'Erreur',
            detail: 'Impossible de charger la pièce jointe pour l\'aperçu.'
          });
          this.previewVisible = false;
        }
      });
  }

  closePreview() {
    this.previewVisible = false;
    this.previewUrl = null;
    if (this.rawPreviewUrl) {
      window.URL.revokeObjectURL(this.rawPreviewUrl);
      this.rawPreviewUrl = '';
    }
  }

  formatFileSize(bytes: number): string {
    if (bytes === 0) return '0 Bytes';
    const k = 1024;
    const sizes = ['Bytes', 'Ko', 'Mo', 'Go'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));
    return parseFloat((bytes / Math.pow(k, i)).toFixed(2)) + ' ' + sizes[i];
  }

  loadQuoteDetails(demandeId: string, quoteId: string) {
    this.devisService.getQuoteContext(demandeId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          if (res && res.quotes) {
            const quote = res.quotes.find((q: any) => q.id === quoteId);
            if (quote) {
              this.quoteDetails.set(quote);
            }
          }
        }
      });
  }
}
