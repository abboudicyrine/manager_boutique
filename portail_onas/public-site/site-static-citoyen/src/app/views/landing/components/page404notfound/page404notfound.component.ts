import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';

@Component({
  selector: 'app-page404notfound',
  templateUrl: './page404notfound.component.html',
  styleUrls: ['./page404notfound.component.scss']
})
export class Page404notfoundComponent implements OnInit {

  constructor( private router: Router) { }
  logoImagePath: string = "./assets/images/landing/lOGO_d/logo_onas_white.png"; // Initial image path

  ngOnInit(): void {
  }
  backClicked() {
    this.router.navigate(['landing/accueil'])
  }
}
