import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { Observable } from "rxjs";
import { environment } from "src/environments/environment";

@Injectable({
  providedIn: 'root'
})
export class FactureService {
  url:string= environment.endPoint+'/facture';
  constructor(private _http:HttpClient) { }

  public GetByIdBase(idBase:string){
    return this._http.get(this.url + '/getbyidbase/' + idBase)
  }

  public ListByPdl(idPdl:string){
    return this._http.get(this.url + '/listbyidpdl/' + idPdl)
  }

  public ListImpayeesByClient(idClient:string){
    return this._http.get(this.url + '/listimpbyidclient/' + idClient)
  }

  public ListImpayeesByUser(){
    return this._http.get(this.url + '/listimpbyiduser')
  }

  public NbreImpayeesByUser(){
    return this._http.get(this.url + '/nbreimpbyiduser')
  }
}
