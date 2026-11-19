import { HttpClient } from '@angular/common/http'
import { Injectable } from '@angular/core'
import { Observable } from 'rxjs'
import { environment } from 'src/environments/environment'
import { HistoRoleClient } from '../model/historoleclient'
import { Message } from '../model/message'
import { Utilisateur } from '../model/utilisateur'

@Injectable({
  providedIn: 'root',
})
export class UtilisateurService {
  url: string = environment.endPoint + '/utilisateur'
  constructor(private _http: HttpClient) {}

  public Test() {
    return this._http.get(this.url + '/connect')
  }

  public Create(utilisateur: Utilisateur): Observable<any> {
    return this._http.post(this.url, utilisateur)
  }

  public Authentification(utilisateur: Utilisateur) {
    return this._http.post(this.url + '/auth', utilisateur)
  }

  public SynchroniseByUser() {
    return this._http.get(this.url + '/synchronise')
  }

  public IsLogged() {
    return this._http.get(this.url + '/isLogged')
  }

  public Validation(id: any) {
    return this._http.get(this.url + '/validation/' + id)
  }

  public AddContrat(histRoleClient: HistoRoleClient) {
    return this._http.post(this.url + '/addbranchement', histRoleClient)
  }

  public EnleverContrat(histoRoleClient: HistoRoleClient) {
    return this._http.post(this.url + '/enleverbranchement', histoRoleClient)
  }

  public ChangePasswd(utilisateur: Utilisateur) {
    return this._http.post(this.url + '/changempd', utilisateur)
  }

  public SendMailContact(message: Message) {
    return this._http.post(this.url + '/sendmailcontact', message)
  }

  public MdpOublie(utilisateur: Utilisateur) {
    return this._http.post(this.url + '/mdpoublie', utilisateur)
  }

  public ReenvoiMailValidation(utilisateur: Utilisateur) {
    return this._http.post(this.url + '/reenvoimailvalid', utilisateur)
  }

  public modifierUser(utilisateur: Utilisateur) {
    utilisateur.login = undefined
    return this._http.put(this.url + '/modifierUser', utilisateur)
  }

  public modifierMdp(utilisateur: Utilisateur) {
    utilisateur.login = undefined
    return this._http.put(this.url + '/modifmpd', utilisateur)
  }

  public RefreshAccueil() :Observable<Utilisateur>{
    return this._http.get(this.url + '/refreshaccueil')
  }
}
