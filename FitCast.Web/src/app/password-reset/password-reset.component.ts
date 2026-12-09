import { Component, inject, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { PasswordModule } from 'primeng/password';
import { ButtonModule } from 'primeng/button';
import { ActivatedRoute, Router, RouterLink } from "@angular/router";
import { AccountService } from '../services/account.service';
import { ToastService } from '../services/toast.service';
import { AuthLayoutComponent } from '../shared/auth-layout/auth-layout.component';

@Component({
  selector: 'app-password-reset',
  imports: [FormsModule, PasswordModule, ButtonModule, RouterLink, AuthLayoutComponent],
  templateUrl: './password-reset.component.html',
  styleUrl: './password-reset.component.css'
})
export class PasswordResetComponent implements OnInit {
  newPassword: string = '';
  confirmPassword: string = '';
  rawToken: string = "";

  accountService = inject(AccountService);
  toastService = inject(ToastService);
  route = inject(ActivatedRoute);

  ngOnInit(): void {
    this.rawToken = String(this.route.snapshot.queryParamMap.get('token'));
  }

  resetPassword() {
    if (this.newPassword === this.confirmPassword) {
      console.log('Passwords match, proceed with reset');

      const passwordResetDetails = {
        rawToken: this.rawToken,
        newPassword: this.newPassword
      }
      this.accountService.changeUserPassword(passwordResetDetails).subscribe({
        next: (response) => {
          this.toastService.showSuccess('Password changed', response.message);
        },
        error: (response) => {
          this.toastService.showError("Couldn't change password", response.error.message);
        }
      })
    } else {
      this.toastService.showError("Couldn't change password", 'The passwords don\'t match.');
    }
  }
}
