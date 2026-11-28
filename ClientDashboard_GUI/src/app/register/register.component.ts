import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { IftaLabelModule } from 'primeng/iftalabel';
import { InputTextModule } from 'primeng/inputtext';
import { PasswordModule } from 'primeng/password';
import { AccountService } from '../services/account.service';
import { RegisterDto } from '../models/dtos/register-dto';
import { ApiResponse } from '../models/api-response';
import { ToastService } from '../services/toast.service';
import { Router, RouterLink } from '@angular/router';
import { InputMask } from 'primeng/inputmask';
import { SelectButtonModule } from 'primeng/selectbutton';
import { TagModule } from 'primeng/tag';
import { Dialog } from 'primeng/dialog';
import { UserRole } from '../enums/user-role';
import { SelectModule } from 'primeng/select';
import { getDefaultTimeZoneId, getTimeZoneOptions, TimeZoneOption } from '../helpers/supported-time-zones';

@Component({
  selector: 'app-register',
  imports: [InputTextModule, PasswordModule, IftaLabelModule, FormsModule, Dialog,
     ButtonModule, RouterLink, InputMask, SelectButtonModule, TagModule, SelectModule],
  templateUrl: './register.component.html',
  styleUrl: './register.component.css'
})
export class RegisterComponent {
  accountService = inject(AccountService);
  toastService = inject(ToastService);
  router = inject(Router);

  verifyEmailDialogVisible = false;
  trainerNumberVerified: boolean = false;
  trainerVerificationPhoneNumber: string = "";
  verifiedClientId: number = 0;
  verifiedTrainerId: number = 0;

  firstName: string = "";
  surname: string = "";
  email: string = "";
  phoneNumber: string = "";
  password: string = "";
  confirmPassword: string = "";
  userType: string = "";
  timeZoneId: string = getDefaultTimeZoneId();

  timeZoneOptions: TimeZoneOption[] = getTimeZoneOptions();

  userTypeOptions = [
    { label: 'Trainer', value: 'trainer' },
    { label: 'Client', value: 'client' }
  ];

  userRegister(email: string, firstName: string, surname: string,
    phoneNumber: string, userType: string, clientId: number | null,
    clientsTrainerId: number | null,  password: string, confirmPassword: string){
    
    // Frontend validation
    if(!this.validateRegisterFields(email, firstName, surname, phoneNumber, password, confirmPassword, userType)){
      return;
    }
    
    const roleMap: Record<string,UserRole> = {
          'trainer': UserRole.Trainer,
          'client': UserRole.Client
        }
    const userRole = roleMap[userType];
    
    if(!userRole){
      this.toastService.showError('Check your details', 'Select whether you\'re a trainer or a client.');
      return;
    }

    if(userRole == UserRole.Trainer && !this.timeZoneId){
      this.toastService.showError('Check your details', 'Choose your time zone.');
      return;
    }

    const registerInfo: RegisterDto = {
      firstName : firstName,
      surname: surname,
      email : email, 
      phoneNumber: phoneNumber,
      role : userRole,
      clientId : clientId || null,
      clientsTrainerId : clientsTrainerId || null,
      password: password,
      confirmPassword: confirmPassword,
      timeZoneId: userRole == UserRole.Trainer ? this.timeZoneId : null // clients don't have a schedule zone
    }
    this.accountService.register(registerInfo).subscribe({
      next: (response : ApiResponse<string>) => {
        this.toastService.showSuccess('Account created', response.message);
        if(userRole == UserRole.Trainer){
          this.verifyEmailDialogVisible = true;
        }
        console.log(response);
      },
      error: (response) => {
        this.toastService.showError("Couldn't create account", response.error.message);
        console.log(response)
      }
    });
  }

  verifyClientUnderTrainer(trainerPhoneNumber: string, clientFirstName: string){
    if(!trainerPhoneNumber || trainerPhoneNumber.trim() === ''){
      this.toastService.showError('Check your details', 'Enter your trainer\'s phone number.');
      return;
    }

    if(!clientFirstName || clientFirstName.trim() === ''){
      this.toastService.showError('Check your details', 'Enter your first name as your trainer saved it.');
      return;
    }

    this.accountService.clientVerifyUnderTrainer(trainerPhoneNumber, clientFirstName).subscribe({
      next: (response) => {
        this.trainerNumberVerified = true;
        this.verifiedClientId = response.data.clientId;
        this.verifiedTrainerId = response.data.trainerId;
        console.log("Verified client id: " + this.verifiedClientId);
        console.log("Verified trainer id: " + this.verifiedTrainerId)

        this.toastService.showSuccess('Details verified', response.message);
      },
      error: (response) => {
        this.toastService.showError("Couldn't verify details", response.error.message);
      }
    })
  }

  private validateRegisterFields(email: string, firstName: string, surname: string, 
    phoneNumber: string, password: string, confirmPassword: string, userType: string): boolean {
    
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

    if(!userType || userType.trim() === ''){
      this.toastService.showError('Check your details', 'Select whether you\'re a trainer or a client.');
      return false;
    }

    return true;
  }
}
