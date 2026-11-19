import { HttpClient } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { Observable } from "rxjs";
import { environment } from "src/environments/environment";
import { Reclamation } from "../model/reclamation";
import { SimulationFacture } from "../model/simulationFacture";


@Injectable({
  providedIn: 'root'
})
export class ReclamationService {
  url:string= environment.endPoint+'/reclamation';
  constructor(private _http:HttpClient) { }

  public Create(reclamation: Reclamation){
    reclamation.usr=undefined;
    return this._http.post(this.url + "/create", reclamation)
  }

  public RecupLastMrdBySpt(simulationFacture: SimulationFacture){
    return this._http.post(this.url + "/recuplastmrdbyspt", simulationFacture)
  }

  public SimulationFacture(simulationFacture: SimulationFacture){
    return this._http.post(this.url + "/simulationfacture", simulationFacture)
  }
}
