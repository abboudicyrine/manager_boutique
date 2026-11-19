import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { Observable } from "rxjs";
import { environment } from "src/environments/environment";

@Injectable({
  providedIn: 'root'
})
export class HistoreclamationService {
  url:string= environment.endPoint+'/historeclamation';
  constructor(private _http:HttpClient) { }

  public ListAnnuleesByClient(idClient:string){
    return this._http.get(this.url + '/listannulbyclient/' + idClient)
  }

  public ListAnnuleesByUser(){
    return this._http.get(this.url + '/listannulbyuser')
  }

  public ListByPdl(idPdl:string){
    return this._http.get(this.url + '/listbypdl/' + idPdl)
  }

  public ListEnCoursByClient(idClient:string){
    return this._http.get(this.url + '/listencoursbyclient/' + idClient)
  }

  public ListEnCoursByUser(){
    return this._http.get(this.url + '/listencoursbyuser')
  }
}
