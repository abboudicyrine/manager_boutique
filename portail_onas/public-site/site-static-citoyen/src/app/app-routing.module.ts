import { LandingLayoutComponent } from "./shared/components/layouts/landing-layout/landing-layout.component";
import { NgModule } from "@angular/core";
import { Routes, RouterModule } from "@angular/router";

const routes: Routes = [
  {
    path: "",
    // comment out this 2 line to make any landing demo as your root .
    redirectTo: "landing/accueil",
    pathMatch: "full",
  },
  {
    path: "",
    component: LandingLayoutComponent,
    children: [
      {
        path: "landing",
        loadChildren: () =>
          import("./views/landing/landing.module").then((m) => m.LandingModule),
      },
    ],
  },
];

@NgModule({
  imports: [RouterModule.forRoot(routes, { useHash: true })],
  exports: [RouterModule],
})
export class AppRoutingModule { }
