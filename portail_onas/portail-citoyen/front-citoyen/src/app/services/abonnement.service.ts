import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { Observable } from "rxjs";
import { environment } from "src/environments/environment";

@Injectable()
export class AbonnementService {
  url:string= environment.endPoint+'/abonnement';
  constructor(private _http:HttpClient) { }

  public GetByPdl(idPdl : string){
    return this._http.get(this.url + '/getbypdl/' + idPdl);
  }

  public GetByidContrat(idContrat : string){
    return this._http.get(this.url + '/getbyidcontrat/' + idContrat);
  }
}
