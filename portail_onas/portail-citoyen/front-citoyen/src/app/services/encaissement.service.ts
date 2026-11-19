import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { Observable } from "rxjs";
import { environment } from "src/environments/environment";
import { Encaissement } from "../model/encaissement";

@Injectable()
export class EncaissementService {
  url: string = environment.endPoint + '/encaissement';
  constructor(private _http: HttpClient) { }

  public CreateForListeFacture(encaissement: Encaissement) {
    return this._http.post(this.url, encaissement)
  }

  public GetById(id: string) {
    return this._http.get(this.url + '/getwithlistfacturebyid/' + id)
  }
}
