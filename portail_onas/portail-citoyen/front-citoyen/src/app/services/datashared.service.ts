import { Injectable } from '@angular/core';
import { BehaviorSubject } from 'rxjs';

@Injectable()
export class DatasharedService {

  bodyPaiementPtt : string="";
  idForPtt : string="";
  private sourceBodyPaiementPtt = new BehaviorSubject(this.bodyPaiementPtt);
  private sourceIdForPtt = new BehaviorSubject(this.idForPtt);


  currentIdForPtt = this.sourceIdForPtt.asObservable();
  currentBodyPaiementPtt = this.sourceBodyPaiementPtt.asObservable();

  constructor() { }

  changeIdForPtt(id: string) {
    this.sourceIdForPtt.next(id);
  }
  changeBodyPaiementPtt(body: string) {
    this.sourceBodyPaiementPtt.next(body);
  }
}
