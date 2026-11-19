import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { Observable } from "rxjs";
import { environment } from "src/environments/environment";

@Injectable({
  providedIn: 'root'
})
export class PointsdecomptageService {
  url:string= environment.endPoint+'/pointsdecomptage';
  constructor(private _http:HttpClient) { }

  public GetByIdBase(idBase:string){
    return this._http.get(this.url + '/getbyidbase/' + idBase)
  }

  public GetByIdWithAllDetails(idPdl:string, idClient:string){
    return this._http.get(this.url + '/getbyidwithalldetails/' + idPdl+'/'+idClient)
  }

  public GetByIdWithAllDetails2(idPdl:string){
    return this._http.get(this.url + '/getbyidwithalldetails2/' + idPdl)
  }
}
