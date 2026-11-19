import { Component, inject } from '@angular/core';
import { RouterModule } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { LanguageService } from './app/core/services/language.service';


@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterModule, ToastModule, ConfirmDialogModule],
  template: `
    <p-toast appendTo="body" [baseZIndex]="12000" />
    <p-confirmDialog />
    <router-outlet></router-outlet>
    `
})
export class AppComponent {
    private languageService = inject(LanguageService);

    constructor() {
        this.languageService.init();
    }
}
