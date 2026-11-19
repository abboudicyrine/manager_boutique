import { Component, OnInit } from '@angular/core';
import { HistoReclamation } from 'src/app/model/historeclamation';
import { HistoreclamationService } from 'src/app/services/historeclamation.service';

@Component({
  selector: 'app-reclamrejetes',
  templateUrl: './reclamrejetes.component.html',
  styleUrls: ['./reclamrejetes.component.scss']
})
export class ReclamrejetesComponent implements OnInit {
  listReclamenAnnulees: HistoReclamation[] = []
  constructor(private historeclamationService: HistoreclamationService) { }

  ngOnInit(): void {
    this.historeclamationService.ListAnnuleesByUser().subscribe((data: any) => {
      this.listReclamenAnnulees = data
      console.log(this.listReclamenAnnulees);

    })
  }

}
