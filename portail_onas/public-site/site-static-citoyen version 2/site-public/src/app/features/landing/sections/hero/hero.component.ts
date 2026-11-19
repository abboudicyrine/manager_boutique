import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { TooltipModule } from 'primeng/tooltip';
import { RedirectService } from '../../../../core/services/redirect.service';
import { SharedAnimations } from '../../../../shared/animations/shared-animations';
import { ScrollToDirective } from '../../../../shared/directives/scroll-to.directive';

@Component({
    selector: 'app-hero',
    standalone: true,
    imports: [CommonModule, TranslateModule, ButtonModule, TooltipModule, ScrollToDirective],
    animations: [SharedAnimations],
    templateUrl: './hero.component.html',
    styles: [``]
})
export class HeroComponent {
    redirectService = inject(RedirectService);
}
