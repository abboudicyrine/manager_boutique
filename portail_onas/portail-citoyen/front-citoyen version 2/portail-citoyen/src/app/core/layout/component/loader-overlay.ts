import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ProgressSpinnerModule } from 'primeng/progressspinner';

@Component({
  selector: 'app-loader-overlay',
  standalone: true,
  imports: [CommonModule, ProgressSpinnerModule],
  template: `
    <div
      class="fixed inset-0 z-[999999] bg-slate-900/10 backdrop-blur-md flex items-center justify-center animate-fadein"
      role="alert"
      aria-live="assertive"
    >
      <div
        class="bg-white/80 dark:bg-slate-900/80 backdrop-blur-xl border border-white/20 dark:border-slate-700/30 rounded-3xl px-8 py-6 shadow-2xl flex flex-col items-center gap-4 min-w-[200px]"
      >
        <div class="relative flex items-center justify-center">
            <!-- Custom Loader Rings -->
            <div class="w-16 h-16 rounded-full border-4 border-slate-100 dark:border-slate-800"></div>
            <div class="absolute w-16 h-16 rounded-full border-4 border-t-onas-primary border-r-transparent border-b-transparent border-l-transparent animate-spin"></div>
            <div class="absolute w-12 h-12 rounded-full border-4 border-t-transparent border-r-onas-accent border-b-transparent border-l-transparent animate-spin-reverse"></div>
        </div>

        <span class="text-slate-700 dark:text-slate-200 font-semibold tracking-wide text-lg">
          {{ label }}
        </span>
      </div>
    </div>
  `,
  styles: [`
    .animate-spin-reverse {
        animation: spin-reverse 1.5s linear infinite;
    }

    @keyframes spin-reverse {
        from { transform: rotate(360deg); }
        to { transform: rotate(0deg); }
    }

    .border-t-onas-primary {
        border-top-color: #2495cd;
    }

    .border-r-onas-accent {
        border-right-color: #226a7b;
    }
  `]
})
export class LoaderOverlay {
  @Input() label = 'Loading...';
  @Input() ariaLabel = 'Application loading';
  @Input() size = '48px';
}
