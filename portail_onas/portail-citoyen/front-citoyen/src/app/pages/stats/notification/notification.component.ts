import { Component, OnInit } from '@angular/core';
import { NotificationService } from 'src/app/services/notification.service';

@Component({
  selector: 'app-notification',
  templateUrl: './notification.component.html',
  styleUrls: ['./notification.component.scss']
})
export class NotificationComponent implements OnInit {
  listNotification: Notification[] =[]
  constructor(private notificationService: NotificationService) { }

  ngOnInit(): void {
    this.notificationService.ListNotificationByUser().subscribe((data: any) => {
      this.listNotification = data
      console.log(this.listNotification);
    })
  }
}
