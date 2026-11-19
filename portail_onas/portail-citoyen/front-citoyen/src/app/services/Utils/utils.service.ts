import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root'
})
export class UtilsService {

  constructor() { }

  store(key: string, value: any): void {
    sessionStorage.setItem(key, JSON.stringify(value));
  }

  retrieve(key: string): any {
    const item = sessionStorage.getItem(key);
    return item ? JSON.parse(item) : null;
  }

  clear(): void {
    sessionStorage.clear();
  }

  clearExcept(exceptKey: string): void {
    for (let i = 0; i < sessionStorage.length; i++) {
      const key = sessionStorage.key(i);
      if (key !== exceptKey) {
        sessionStorage.removeItem(key);
      }
    }
  }
}
