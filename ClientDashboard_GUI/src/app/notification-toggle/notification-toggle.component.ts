import { Component, EventEmitter, inject, Input, OnInit, Output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ToggleSwitch } from 'primeng/toggleswitch';
import { ButtonModule } from 'primeng/button';
import { NotificationService } from '../services/notification.service';
import { AccountService } from '../services/account.service';
import { ToastService } from '../services/toast.service';
import { NotificationResponseDto } from '../models/dtos/notification-response-dto';
import { CommunicationType } from '../enums/communication-type';
import { NotificationType } from '../enums/notification-type';

@Component({
  selector: 'app-notification-toggle',
  imports: [ToggleSwitch, FormsModule, CommonModule, ButtonModule, RouterLink],
  templateUrl: './notification-toggle.component.html',
  styleUrl: './notification-toggle.component.css'
})
export class NotificationToggleComponent implements OnInit {
  @Input() latestNotifications: NotificationResponseDto[] | null = null;
  @Output() viewAllClicked = new EventEmitter<void>();

  accountService = inject(AccountService);
  notificationService = inject(NotificationService);
  toastService = inject(ToastService);

  smsNotificationsToggled: boolean | undefined;
  communicationType = CommunicationType;

  ngOnInit(): void {
    this.gatherNotificationStatus();
  }

  onNotificationToggle(event: {checked: boolean}){
    this.smsNotificationsToggled = event.checked;
    const statusInfo = {
      notificationStatus: this.smsNotificationsToggled
    }

    this.notificationService.toggleUserSMSNotificationStatus(statusInfo).subscribe({
      next: (response) => {
        this.toastService.showSuccess('Notification setting updated', response.message);
      },
      error: (response) => {
        this.toastService.showError("Couldn't update notification setting", response.error.message);
      }
    });
  }

  gatherNotificationStatus() {
    this.notificationService.gatherUserNotificationStatus().subscribe({
      next: (response) => {
        this.smsNotificationsToggled = response.data ?? false;
      }
    })
  }

  getCommunicationType(type: CommunicationType) : string{
    switch(type) {
      case CommunicationType.Sms:
        return 'SMS';
      case CommunicationType.Email:
        return 'Email';
      case CommunicationType.InApp:
        return 'In-App';
      default:
        return 'Unknown';
    }
  }

  getNotificationTypeIcon(type: NotificationType): string {
    switch(type) {
      case NotificationType.TrainerBlockCompletionReminder:
      case NotificationType.ClientBlockCompletionReminder:
        return 'pi-calendar-times';
      case NotificationType.NewClientConfigurationReminder:
        return 'pi-user-plus';
      case NotificationType.ClientStepsTrackedNotification:
        return 'pi-chart-line';
      case NotificationType.DailySessionSyncNotification:
        return 'pi-history';
      case NotificationType.PendingPaymentCreatedAlert:
        return 'pi-credit-card';
      case NotificationType.QuickAddWorkoutReminder:
        return 'pi-bolt';
      default:
        return 'pi-bell';
    }
  }
}
