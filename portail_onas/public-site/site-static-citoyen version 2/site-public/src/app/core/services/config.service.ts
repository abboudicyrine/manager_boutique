import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, shareReplay } from 'rxjs';

export interface AppConfig {
    loginUrl: string;
    registerUrl: string;
}

@Injectable({
    providedIn: 'root'
})
export class ConfigService {
    private http = inject(HttpClient);
    private configUrl = 'assets/configuration/config.json';

    private config$ = this.http.get<AppConfig>(this.configUrl).pipe(shareReplay(1));

    getConfig(): Observable<AppConfig> {
        return this.config$;
    }
}
