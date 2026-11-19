import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { Observable } from "rxjs";
import { environment } from "src/environments/environment";

@Injectable({
  providedIn: 'root'
})
export class NotificationService {
  url:string= environment.endPoint+'/notification';
  constructor(private _http:HttpClient) { }

  public ListNotificationByUser(){
    return this._http.get(this.url + '/listnotifbyiduser')
  }

  public NbreNotificationByUser(){
    return this._http.get(this.url + '/nbrenotifbyiduser')
  }
}
