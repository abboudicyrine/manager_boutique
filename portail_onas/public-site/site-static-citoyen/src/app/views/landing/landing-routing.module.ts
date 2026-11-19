import { NgModule } from "@angular/core";
import { Routes, RouterModule } from '@angular/router';
import { AccueilComponent } from "./accueil/accueil.component";
import { TarificationComponent } from "./components/tarification/tarification.component";
import { Page404notfoundComponent } from "./components/page404notfound/page404notfound.component";

const routes: Routes = [

  {
    path: "accueil",
    component: AccueilComponent
  },
  {
    path: "tarification",
    component: TarificationComponent
  },
  { path: '**', component: Page404notfoundComponent },
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class LandingRoutingModule { }
