import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { PasswordModule } from 'primeng/password';
import { LoginDto } from '../models/dtos/login-dto';
import { AccountService } from '../services/account.service';
import { Router, RouterLink } from '@angular/router';
import { MessageService } from 'primeng/api';
import { ApiResponse } from '../models/api-response';
import { ToastService } from '../services/toast.service';
import { UserDto } from '../models/dtos/user-dto';
import { AuthLayoutComponent } from '../shared/auth-layout/auth-layout.component';

@Component({
  selector: 'app-login',
  imports: [InputTextModule, PasswordModule, FormsModule,
     ButtonModule, RouterLink, AuthLayoutComponent],
  templateUrl: './login.component.html',
  styleUrl: './login.component.css'
})
export class LoginComponent {
  messageService = inject(MessageService);
  accountService = inject(AccountService);
  toastService = inject(ToastService);
  router = inject(Router);

  email: string = "";
  password: string = "";
  storageItem = "token";

  userLogin(email: string, password: string){
    if(!this.validateLoginFields(email, password)){
      return;
    }

    const loginInfo: LoginDto = {
      email: email,
      password: password
    }
    this.accountService.login(loginInfo).subscribe({
      next: (response : ApiResponse<UserDto>) => {
        localStorage.setItem(this.storageItem, response.data?.token ?? '' );
        this.accountService.currentUser.set(response.data ?? null);

        this.toastService.showSuccess('Welcome back', 'Taking you to your clients.');
        this.router.navigateByUrl('client-info');
      },
      error: (response) => {
        this.toastService.showError("Couldn't log in", response.error.message);
        console.log("Error logging in and fetching jwt token ", response.error.message);
      }
    })
  }

  sendVerificationEmail(userEmail: string){
    if(!userEmail || userEmail.trim() === ''){
      this.toastService.showError('Check your details', 'Enter your email.');
      return;
    }

    this.accountService.resendEmailVerification(this.email).subscribe({
      next: (response) => {
        this.toastService.showSuccess('Email sent', response.message);
      },
      error: (response) => {
        this.toastService.showError("Couldn't send email", response.error.message);
      }
    })
  }

  sendResetEmail(userEmail: string){
    if(!userEmail || userEmail.trim() === ''){
      this.toastService.showError('Check your details', 'Enter your email.');
      return;
    }

    this.accountService.sendPasswordResetEmail(userEmail).subscribe({
      next: (response) => {
        this.toastService.showSuccess('Email sent', response.message);
      },
      error: (response) => {
        this.toastService.showError("Couldn't send email", response.error.message);
      }
    })
  }

  userLogout(storageItem: string){
    this.accountService.logout(storageItem);
    this.accountService.currentUser.set(null);
    console.log("User logged out, current user is now: ", this.accountService.currentUser());
    this.router.navigateByUrl('');
  }

  private validateLoginFields(email: string, password: string): boolean {
    if(!email || email.trim() === ''){
      this.toastService.showError('Check your details', 'Enter your email.');
      return false;
    }

    if(!password || password.trim() === ''){
      this.toastService.showError('Check your details', 'Enter your password.');
      return false;
    }

    return true;
  }
}
