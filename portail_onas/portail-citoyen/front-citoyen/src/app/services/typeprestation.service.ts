import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { Observable } from "rxjs";
import { environment } from "src/environments/environment";

@Injectable({
  providedIn: 'root'
})
export class TypeprestationService {
  url: string = environment.endPoint + '/typeprestation';
  constructor(private _http: HttpClient) { }

  public ListAll() {
    return this._http.get(this.url + '/listall')
  }
}
