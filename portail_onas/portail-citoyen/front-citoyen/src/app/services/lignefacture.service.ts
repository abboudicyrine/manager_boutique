import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { Observable } from "rxjs";
import { environment } from "src/environments/environment";

@Injectable()
export class LignefactureService {

  url:string= environment.endPoint+'/lignefacture';

  constructor(private _http:HttpClient) { }

  listSelonFacture(idFacture:number){
    return this._http.get(this.url + '/lignesbyidfacture/' + idFacture)
  }
}
