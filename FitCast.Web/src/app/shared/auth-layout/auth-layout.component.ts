import { Component } from '@angular/core';
import { LogoComponent } from '../logo/logo.component';

@Component({
  selector: 'app-auth-layout',
  imports: [LogoComponent],
  templateUrl: './auth-layout.component.html'
})
export class AuthLayoutComponent {
  features: string[] = [
    'Week calendar with recurring bookings',
    'Block sessions and outstanding payments',
    'Earned, collected and outstanding revenue'
  ];
}
