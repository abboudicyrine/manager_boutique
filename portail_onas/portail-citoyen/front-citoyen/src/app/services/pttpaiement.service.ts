import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { Observable } from "rxjs";
import { environment } from "src/environments/environment";
import { Encaissement } from "../model/encaissement";

@Injectable()
export class PttpaiementService {

  url:string= environment.endPoint+'/pttpaiement';
  constructor(private _http:HttpClient) { }

  public Proceed(encaissement:Encaissement){
    encaissement.usr = undefined;
    return this._http.post(this.url + '/proceedpay', encaissement)
  }

  public Proceed2(){
    return this._http.post(this.url + '/proceedpay2',null)
  }

  public VerifEncaissement (idref:string){
    return this._http.get(this.url + '/verifEncaissement/'+idref)
  }
}
