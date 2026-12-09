import { Component, effect, inject } from '@angular/core';
import { MenuItem } from 'primeng/api';
import { Menu } from 'primeng/menu';
import { Avatar } from 'primeng/avatar';
import { ButtonModule } from 'primeng/button';
import { TooltipModule } from 'primeng/tooltip';
import { LogoComponent } from '../shared/logo/logo.component';
import { LoginComponent } from '../login/login.component';
import { AccountService } from '../services/account.service';
import { DrawerModule } from 'primeng/drawer';
import { NotificationToggleComponent } from '../notification-toggle/notification-toggle.component';
import { UserRole } from '../enums/user-role';
import { OverlayBadgeModule } from 'primeng/overlaybadge';
import { NotificationService } from '../services/notification.service';
import { LayoutService } from '../services/layout.service';
import { NotificationResponseDto } from '../models/dtos/notification-response-dto';
import { NotificationReadStatusDto } from '../models/dtos/notification-read-status-dto';

@Component({
  selector: 'app-navbar',
  imports: [Menu, Avatar, ButtonModule, TooltipModule, LogoComponent, DrawerModule, NotificationToggleComponent, OverlayBadgeModule],
  providers: [LoginComponent],
  templateUrl: './user-navbar.html',
  styleUrl: './user-navbar.css'
})
export class UserNavbar{

    loginComponent = inject(LoginComponent);
    accountService = inject(AccountService);
    notificationService = inject(NotificationService);
    layoutService = inject(LayoutService);

    sidebarItems: MenuItem[] = [];
    accountMenuItems: MenuItem[] = [];
    mobileMenuItems: MenuItem[] = [];
    latestNotifications: NotificationResponseDto[] = [];
    notificationVisibility: boolean = false;
    mobileNavVisible: boolean = false;

    constructor(){
        effect(() => {
            const user = this.accountService.currentUser();

            if(!user){
                this.sidebarItems = [];
                this.accountMenuItems = [];
                this.mobileMenuItems = [];
                return;
            }
            this.notificationService.refreshUnreadCount();

        });

        // watch signal and rebuild when the signal changes
        effect(() => {
            const user = this.accountService.currentUser();

            if(user){
                this.buildMenuItems(user.role);
            }
        })

    }

    buildMenuItems(role: UserRole){
        if(role == UserRole.Trainer){
            this.sidebarItems = [
            {
                label: 'Calendar',
                routerLink: '/calendar',
                icon: 'pi pi-calendar'
            },
            {
                label: 'Clients',
                routerLink: '/client-info',
                icon: 'pi pi-users'
            },
            {
                label: 'Workouts',
                routerLink: '/client-workouts',
                icon: 'pi pi-clipboard'
            },
            {
                label: 'Payments',
                routerLink: '/client-payments',
                icon: 'pi pi-credit-card'
            },
            {
                label: 'Analytics',
                routerLink: '/trainer-analytics',
                icon: 'pi pi-chart-bar'
            },
            {
                label: 'Notifications',
                routerLink: '/notifications',
                icon: 'pi pi-bell'
            },

        ];
        this.accountMenuItems = [
            {
                label: 'Profile',
                routerLink: '/trainer-profile',
                icon: 'pi pi-user'
            },
            {
                label: 'Home page',
                routerLink: '/',
                icon: 'pi pi-home'
            },
            {
                separator: true
            },
            {
                label: 'Sign out',
                icon: 'pi pi-sign-out',
                styleClass: 'menu-item-danger',
                command: () => this.loginComponent.userLogout(this.loginComponent.storageItem)
            },
        ]
        }
        else {
            this.sidebarItems = [];
            this.accountMenuItems = [
                {
                label: 'Home page',
                routerLink: '/',
                icon: 'pi pi-home'
            },
            {
                separator: true
            },
            {
                label: 'Sign out',
                icon: 'pi pi-sign-out',
                styleClass: 'menu-item-danger',
                command: () => this.loginComponent.userLogout(this.loginComponent.storageItem)
            },
            ];
        }

        this.mobileMenuItems = [...this.sidebarItems, ...this.accountMenuItems];

        if(this.layoutService.sidebarCollapsed()){
            this.sidebarItems = this.withLabelTooltips(this.sidebarItems);
        }
    }

    onNotificationBellClick(){
        this.notificationVisibility = true;
        this.onNotificationDrawerOpen();
    }

    onNotificationDrawerOpen(){
        const userId = this.accountService.currentUser()?.id;
        if(!userId) return;

        this.notificationService.gatherLatestUserNotifications().subscribe({
            next: (response) => {
                this.latestNotifications = response.data ?? [];
                const notificationIds = this.latestNotifications.map((notification) => notification.id);

                if(notificationIds.length > 0){
                    const readStatus: NotificationReadStatusDto = {
                        userId,
                        notificationIds: notificationIds
                    };

                    this.notificationService.markUserNotificationsAsRead(readStatus).subscribe({
                        next: () => {
                            this.notificationService.refreshUnreadCount();
                        }
                    });
                }
            }
        });
    }

    getBellBadge(): string {
        return this.notificationService.unreadNotificationCount().toString();
    }

    onViewAllNotifications(){
        this.notificationVisibility = false;
    }

    private withLabelTooltips(items: MenuItem[]): MenuItem[] {
        return items.map(item => ({
            ...item,
            tooltipOptions: { tooltipLabel: item.label, tooltipPosition: 'right' }
        }));
    }
}
