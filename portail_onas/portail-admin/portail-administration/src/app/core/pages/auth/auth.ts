import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';



@Component({
    selector: 'app-auth',
    standalone: true,
    imports: [ RouterOutlet],
    template: `
        <div class="bg-surface-0 dark:bg-surface-900">
            <div id="home" class="landing-wrapper overflow-hidden">
                  <router-outlet></router-outlet>
            </div>
        </div>
    `
})
export class Auth { }
