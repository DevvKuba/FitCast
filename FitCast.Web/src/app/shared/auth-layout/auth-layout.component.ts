import { Component } from '@angular/core';

@Component({
  selector: 'app-auth-layout',
  templateUrl: './auth-layout.component.html'
})
export class AuthLayoutComponent {
  features: string[] = [
    'Week calendar with recurring bookings',
    'Block sessions and outstanding payments',
    'Earned, collected and outstanding revenue'
  ];
}
