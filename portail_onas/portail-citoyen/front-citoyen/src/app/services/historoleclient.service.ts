import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { Observable } from "rxjs";
import { environment } from "src/environments/environment";

@Injectable({
  providedIn: 'root'
})
export class HistoroleclientService {
  url:string= environment.endPoint+'/historoleclient';
  constructor(private _http:HttpClient) { }

  public ListByClient(idClient:string){
    return this._http.get(this.url + '/listbyclient/' + idClient)
  }

  public ListByUser(){
    return this._http.get(this.url + '/listbyuser')
  }
}
