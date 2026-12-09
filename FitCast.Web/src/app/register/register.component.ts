import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { PasswordModule } from 'primeng/password';
import { AccountService } from '../services/account.service';
import { RegisterDto } from '../models/dtos/register-dto';
import { ApiResponse } from '../models/api-response';
import { ToastService } from '../services/toast.service';
import { Router, RouterLink } from '@angular/router';
import { InputMask } from 'primeng/inputmask';
import { Dialog } from 'primeng/dialog';
import { SelectModule } from 'primeng/select';
import { AuthLayoutComponent } from '../shared/auth-layout/auth-layout.component';
import { getDefaultTimeZoneId, getTimeZoneOptions, TimeZoneOption } from '../helpers/supported-time-zones';

@Component({
  selector: 'app-register',
  imports: [InputTextModule, PasswordModule, FormsModule, Dialog,
     ButtonModule, RouterLink, InputMask, SelectModule, AuthLayoutComponent],
  templateUrl: './register.component.html',
  styleUrl: './register.component.css'
})
export class RegisterComponent {
  accountService = inject(AccountService);
  toastService = inject(ToastService);
  router = inject(Router);

  verifyEmailDialogVisible = false;

  firstName: string = "";
  surname: string = "";
  email: string = "";
  phoneNumber: string = "";
  password: string = "";
  confirmPassword: string = "";
  timeZoneId: string = getDefaultTimeZoneId();

  timeZoneOptions: TimeZoneOption[] = getTimeZoneOptions();

  userRegister(email: string, firstName: string, surname: string,
    phoneNumber: string, password: string, confirmPassword: string){
    if(!this.validateRegisterFields(email, firstName, surname, phoneNumber, password, confirmPassword)){
      return;
    }

    const registerInfo: RegisterDto = {
      firstName : firstName,
      surname: surname,
      email : email,
      phoneNumber: phoneNumber,
      password: password,
      confirmPassword: confirmPassword,
      timeZoneId: this.timeZoneId
    }
    this.accountService.register(registerInfo).subscribe({
      next: (response : ApiResponse<string>) => {
        this.toastService.showSuccess('Account created', response.message);
        this.verifyEmailDialogVisible = true;
      },
      error: (response) => {
        this.toastService.showError("Couldn't create account", response.error.message);
      }
    });
  }

  private validateRegisterFields(email: string, firstName: string, surname: string,
    phoneNumber: string, password: string, confirmPassword: string): boolean {
    
    if(!firstName || firstName.trim() === ''){
      this.toastService.showError('Check your details', 'Enter your first name.');
      return false;
    }

    if(!surname || surname.trim() === ''){
      this.toastService.showError('Check your details', 'Enter your surname.');
      return false;
    }

    if(!email || email.trim() === ''){
      this.toastService.showError('Check your details', 'Enter your email.');
      return false;
    }

    if(!phoneNumber || phoneNumber.trim() === ''){
      this.toastService.showError('Check your details', 'Enter your phone number.');
      return false;
    }

    if(!password || password.trim() === ''){
      this.toastService.showError('Check your details', 'Enter a password.');
      return false;
    }

    if(!confirmPassword || confirmPassword.trim() === ''){
      this.toastService.showError('Check your details', 'Confirm your password.');
      return false;
    }

    if(password !== confirmPassword){
      this.toastService.showError('Check your details', 'The passwords don\'t match.');
      return false;
    }

    if(!this.timeZoneId){
      this.toastService.showError('Check your details', 'Choose your time zone.');
      return false;
    }

    return true;
  }
}
