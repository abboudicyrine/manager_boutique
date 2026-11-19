import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { ConfigService } from 'src/app/services/config.service';

@Component({
  selector: 'app-intro-accueil',
  templateUrl: './intro-accueil.component.html',
  styleUrls: ['./intro-accueil.component.scss']
})
export class IntroAccueilComponent implements OnInit {
  loginUrl: string;
  registerUrl: string;
  constructor(private router: Router, private configService: ConfigService) { }

  ngOnInit(): void {
    this.configService.getConfig().subscribe(config => {
      this.loginUrl = config.loginUrl;
      this.registerUrl = config.registerUrl;
      console.log(this.openExternalUrl);

    });
  }
  openExternalUrl(route: string): void {
    let externalUrl: string;

    if (route === 'login') {

      // URL for local dev 
      /*   externalUrl = 'http://localhost:4200/#/security/login'; */

      // URL Login web dynamic from config json
      externalUrl = this.loginUrl + '/#/security/login';
    } else if (route === 'register') {

      // URL for local dev
      /* externalUrl = 'http://localhost:4200/#/security/register'; */

      // URL Registre web dynamic from config json
      externalUrl = this.registerUrl + '/#/security/register';
    }
    window.location.href = externalUrl;

    /*  window.open(externalUrl, '_blank'); */
  }
}
