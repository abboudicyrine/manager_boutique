import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { LoaderStore } from '../../ui/loader.store';
import { ProgressBarModule } from 'primeng/progressbar';

@Component({
  selector: 'app-top-progress-bar',
  standalone: true,
  imports: [CommonModule, ProgressBarModule],
  template: `
    @if (loader.progressBarActive()) {
        <div class="fixed top-0 left-0 w-full z-[10000] h-[3px] overflow-hidden">
            <div class="h-full bg-onas-loading-gradient animate-loading-bar"></div>
        </div>
    }
  `,
  styles: [`
    .bg-onas-loading-gradient {
        background: linear-gradient(90deg, #2495cd 0%, #226a7b 50%, #2495cd 100%);
        background-size: 200% 100%;
        width: 100%;
    }

    .animate-loading-bar {
        animation: loading-bar-motion 2s linear infinite;
    }

    @keyframes loading-bar-motion {
        0% { transform: translateX(-100%); }
        100% { transform: translateX(100%); }
    }
  `]
})
export class TopProgressBar {
  protected loader = inject(LoaderStore);
}
