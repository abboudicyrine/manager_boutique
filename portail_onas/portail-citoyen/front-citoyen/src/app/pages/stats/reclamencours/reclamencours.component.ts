import { Component, OnInit } from '@angular/core';
import { HistoReclamation } from 'src/app/model/historeclamation';
import { HistoreclamationService } from 'src/app/services/historeclamation.service';
@Component({
  selector: 'app-reclamencours',
  templateUrl: './reclamencours.component.html',
  styleUrls: ['./reclamencours.component.scss']
})
export class ReclamencoursComponent implements OnInit {
  listReclamencours: HistoReclamation[] = []
  constructor(private historeclamationService: HistoreclamationService) { }

  ngOnInit(): void {
    this.historeclamationService.ListEnCoursByUser().subscribe((data: any) => {
      this.listReclamencours = data
      console.log(this.listReclamencours);

    })
  }
}

