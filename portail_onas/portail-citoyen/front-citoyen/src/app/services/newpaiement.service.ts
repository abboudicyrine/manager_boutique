import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { Observable } from "rxjs";
import { environment } from "src/environments/environment";
import { Encaissement } from "../model/encaissement";


@Injectable()
export class NewpaiementService {

  url:string= environment.endPoint+'/newpaiement';
  constructor(private _http:HttpClient) { }

  public Proceed(encaissement:Encaissement){
    encaissement.usr = undefined;
    return this._http.post(this.url + '/proceedpay', encaissement)
  }
}
