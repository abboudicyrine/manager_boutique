import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { Observable } from "rxjs";
import { environment } from "src/environments/environment";
import { PaiementSps } from "../model/paiementSps";

@Injectable()
export class PaiementService {

  url:string;
  constructor(private _http:HttpClient) { }

  public Paiement(paiement:PaiementSps){
    this._http.post(this.url,paiement);
  }

}
