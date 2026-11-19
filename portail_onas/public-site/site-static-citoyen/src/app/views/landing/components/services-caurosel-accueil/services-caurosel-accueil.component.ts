import { Component, OnInit } from '@angular/core'
import { NguCarouselConfig } from '@ngu/carousel'
import {
  listArrondissement,
  listTiles,
} from 'src/app/shared/utils/listArrondissements'
@Component({
  selector: 'app-services-caurosel-accueil',
  templateUrl: './services-caurosel-accueil.component.html',
  styleUrls: ['./services-caurosel-accueil.component.scss'],
})
export class ServicesCauroselAccueilComponent implements OnInit {
  public carouselTileItems: Array<any> = listArrondissement
  public carouselTiles = listTiles
  public carouselTile: NguCarouselConfig = {
    grid: { xs: 1, sm: 2, md: 3, lg: 4, all: 0 },
    slide: 4,
    speed: 250,
    point: {
      visible: true,
    },
    load: 2,
    velocity: 0,
    touch: true,
    easing: 'cubic-bezier(0, 0, 0.2, 1)',
  }
  constructor() { }

  ngOnInit() { }

  onChangeRechercheHandle(e) {
    const rech = e.target.value.toUpperCase();
    this.carouselTileItems = listArrondissement.filter(
      (elm) =>
        elm.Direction.toUpperCase().includes(rech) || elm.Arrondissement.toUpperCase().includes(rech),
    )
  }
}
