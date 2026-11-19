
import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { Observable } from "rxjs";
import { environment } from "src/environments/environment";
import { Client } from "../model/client";


@Injectable()
export class ClientService {
  url:string= environment.endPoint+'/client';
  url2:string= environment.endPoint+'/authentification';
  constructor(private _http:HttpClient) { }

  public Authentification(client:Client){
    return this._http.post(this.url2,client)
  }

  public IsLogged(){
    return this._http.get(this.url + '/isLogged')
  }
}
