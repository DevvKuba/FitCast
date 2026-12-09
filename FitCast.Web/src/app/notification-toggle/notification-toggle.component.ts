import { Component, EventEmitter, inject, Input, Output } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { AccountService } from '../services/account.service';
import { NotificationResponseDto } from '../models/dtos/notification-response-dto';
import { CommunicationType } from '../enums/communication-type';
import { NotificationType } from '../enums/notification-type';
import { EmptyStateComponent } from '../shared/empty-state/empty-state.component';

@Component({
  selector: 'app-notification-toggle',
  imports: [CommonModule, ButtonModule, TagModule, RouterLink, EmptyStateComponent],
  templateUrl: './notification-toggle.component.html',
  styleUrl: './notification-toggle.component.css'
})
export class NotificationToggleComponent {
  @Input() latestNotifications: NotificationResponseDto[] | null = null;
  @Output() viewAllClicked = new EventEmitter<void>();

  accountService = inject(AccountService);

  communicationType = CommunicationType;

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
