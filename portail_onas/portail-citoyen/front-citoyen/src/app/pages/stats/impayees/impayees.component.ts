import { Component, OnInit } from '@angular/core'
import { Facture } from 'src/app/model/facture'
import { FactureService } from 'src/app/services/facture.service'

@Component({
  selector: 'app-impayees',
  templateUrl: './impayees.component.html',
  styleUrls: ['./impayees.component.scss'],
})
export class ImpayeesComponent implements OnInit {
  listFactures: Facture[] = []
  listPagination: any[] = []; // Initialize as an empty array
  pageSize: number = 10; // Number of items per page
  currentPage: number = 1; // Current page number
  constructor(private factureService: FactureService) { }

  ngOnInit(): void {
    this.factureService.ListImpayeesByUser().subscribe((data: any) => {
      this.listFactures = data
      console.log(this.listFactures);
    })
  }
}
