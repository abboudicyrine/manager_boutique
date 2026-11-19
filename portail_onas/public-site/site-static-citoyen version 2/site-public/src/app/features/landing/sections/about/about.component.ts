import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { CardModule } from 'primeng/card';
import { SharedAnimations } from '../../../../shared/animations/shared-animations';

@Component({
    selector: 'app-about',
    standalone: true,
    imports: [CommonModule, TranslateModule, CardModule],
    animations: [SharedAnimations],
    templateUrl: './about.component.html',
    styles: [``]
})
export class AboutComponent {}
