import { Component, OnInit } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { LocalStorage, LocalStorageService, SessionStorageService } from 'ngx-webstorage';
import { listTarif } from 'src/app/shared/utils/listTarif';
import { environment } from 'src/environments/environment';

@Component({
  selector: 'app-tarification',
  templateUrl: './tarification.component.html',
  styleUrls: ['./tarification.component.scss']
})
export class TarificationComponent implements OnInit {
  currentLanguage: string
  listTarif = listTarif;
  selectedUsage: string = '';
  constructor(public translate: TranslateService, private storage: LocalStorageService, private sessionStorageService: SessionStorageService) { }

  ngOnInit(): void {
    console.log(this.selectedUsage);
    this.selectedUsage = this.listTarif[0]?.lib_usage_fr || '';
    this.currentLanguage = this.sessionStorageService.retrieve('lang');
  }
  getImagePath(): string {
    const imagePaths: { [key: string]: string } = {
      "fr": "./assets/images/tarifs/tarification_fr.png",
      "ar": "./assets/images/tarifs/tarification_ar.png",
    };
    this.retrieveValue();
    return imagePaths[this.currentLanguage];
  }
  retrieveValue() {
    this.currentLanguage = this.sessionStorageService.retrieve('lang');
  }
  getDescription(lib_usage: string, lang: string): string {
    const item = this.listTarif.find(item => item.lib_usage_fr === lib_usage);
    return lang === 'fr' ? item.desc_usage_fr : item.desc_usage_ar;
  }

  getArabicUsage(lib_usage: string): string {
    const item = this.listTarif.find(item => item.lib_usage_fr === lib_usage);
    return item.lib_usage_ar;
  }

  getImage(lib_usage: string, lang: string): string {
    const item = this.listTarif.find(item => item.lib_usage_fr === lib_usage);
    if (!item) {
      return ''; // Return an empty string if the item is not found
    }

    const imagePaths: { [key: string]: string } = {
      "fr": `./assets/images/tarifs/${item.fichier_fr}`, // Construct the image path for French language
      "ar": `./assets/images/tarifs/${item.fichier_ar}`  // Construct the image path for Arabic language
    };

    // Return the image path based on the language
    return lang === 'fr' ? imagePaths['fr'] : imagePaths['ar'];

  }

  onMouseEnter(event: MouseEvent) {
    const target = event.target as HTMLImageElement;
    target.classList.add('hovered'); // Add 'hovered' class when mouse enters the image
  }

  onMouseLeave(event: MouseEvent) {
    const target = event.target as HTMLImageElement;
    target.classList.remove('hovered'); // Remove 'hovered' class when mouse leaves the image
  }
  onImageClick(event: MouseEvent) {
    const target = event.target as HTMLImageElement;
    target.classList.toggle('expanded'); // Toggle 'expanded' class when the image is clicked
  }
}


