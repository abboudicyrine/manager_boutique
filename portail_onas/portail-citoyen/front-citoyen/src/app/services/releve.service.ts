import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { SessionStorageService } from "ngx-webstorage";
import { Observable } from "rxjs";
import { environment } from "src/environments/environment";

@Injectable()
export class ReleveService {
  url:string= environment.endPoint+'/releve';
  constructor(private _http:HttpClient, private _sessionStorageService: SessionStorageService) { }

  public ListByPdl(idPdl:string){

    return this._http.get(this.url + '/listbypdl/' + idPdl)
  }
}
