import { Component, OnInit } from "@angular/core";

@Component({
  selector: "app-accueil",
  templateUrl: "./accueil.component.html",
  styleUrls: ["./accueil.component.scss"]
})
export class AccueilComponent implements OnInit {
  backgroundColor = "landing-purple";
  showCustomizer = false;
  constructor() { }

  ngOnInit() { }
}
