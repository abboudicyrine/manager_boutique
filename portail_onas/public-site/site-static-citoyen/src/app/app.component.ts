import { Component, OnInit } from "@angular/core";
import { Router } from "@angular/router";
import { TranslateService } from "@ngx-translate/core";
import { SessionStorageService } from "ngx-webstorage";
import { environment } from "src/environments/environment";
@Component({
  selector: "app-root",
  templateUrl: "./app.component.html",
  styleUrls: ["./app.component.css"]
})
export class AppComponent implements OnInit {
  title = "dexam";
  public isCollapsed = true;
  currentLang = '';
  constructor() {
  }
  ngOnInit(): void {
    
  }


}
