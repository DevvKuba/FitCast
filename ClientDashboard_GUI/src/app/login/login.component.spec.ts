import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { ActivatedRoute } from '@angular/router';
import { MessageService } from 'primeng/api';
import { of, throwError } from 'rxjs';
import { UserRole } from '../enums/user-role';
import { AccountService } from '../services/account.service';
import { ToastService } from '../services/toast.service';

import { LoginComponent } from './login.component';

describe('LoginComponent', () => {
  let component: LoginComponent;
  let fixture: ComponentFixture<LoginComponent>;
  let accountServiceMock: {
    login: jasmine.Spy;
    resendEmailVerification: jasmine.Spy;
    sendPasswordResetEmail: jasmine.Spy;
    logout: jasmine.Spy;
    currentUser: any;
  };
  let toastServiceSpy: jasmine.SpyObj<ToastService>;
  let routerSpy: jasmine.SpyObj<Router>;
  let messageServiceSpy: jasmine.SpyObj<MessageService>;

  beforeEach(async () => {
    // Simulate Angular signal-like API: callable function + .set(...) method.
    const currentUserSignal = jasmine.createSpy('currentUser').and.returnValue(null) as any;
    currentUserSignal.set = jasmine.createSpy('set');

    accountServiceMock = {
      login: jasmine.createSpy('login'),
      resendEmailVerification: jasmine.createSpy('resendEmailVerification'),
      sendPasswordResetEmail: jasmine.createSpy('sendPasswordResetEmail'),
      logout: jasmine.createSpy('logout'),
      currentUser: currentUserSignal
    };

    toastServiceSpy = jasmine.createSpyObj<ToastService>('ToastService', ['showSuccess', 'showError']);
    // RouterLink (used by the "To Register" link in the template) subscribes to router.events
    // and calls createUrlTree internally to track active-link state and resolve its href, so
    // the mock needs more than just navigateByUrl.
    routerSpy = jasmine.createSpyObj<Router>('Router', ['navigateByUrl', 'createUrlTree', 'serializeUrl'], { events: of() });
    routerSpy.createUrlTree.and.returnValue({} as any);
    routerSpy.serializeUrl.and.returnValue('/register');
    messageServiceSpy = jasmine.createSpyObj<MessageService>('MessageService', ['add']);

    await TestBed.configureTestingModule({
      imports: [LoginComponent],
      providers: [
        { provide: AccountService, useValue: accountServiceMock },
        { provide: ToastService, useValue: toastServiceSpy },
        { provide: Router, useValue: routerSpy },
        { provide: MessageService, useValue: messageServiceSpy },
        { provide: ActivatedRoute, useValue: {} }
      ]
    })
    .compileComponents();

    fixture = TestBed.createComponent(LoginComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  describe('validation behavior', () => {
    it('shows validation error and stops login when email is missing', () => {
      component.userLogin('', 'secret');

      expect(toastServiceSpy.showError).toHaveBeenCalledWith('Check your details', 'Enter your email.');
      expect(accountServiceMock.login).not.toHaveBeenCalled();
    });

    it('shows validation error and stops login when password is missing', () => {
      component.userLogin('trainer@fitcast.com', '');

      expect(toastServiceSpy.showError).toHaveBeenCalledWith('Check your details', 'Enter your password.');
      expect(accountServiceMock.login).not.toHaveBeenCalled();
    });
  });

  describe('login and navigation behavior', () => {
    it('logs in and redirects to client-info on success', () => {
      const trainerUser = {
        id: 1,
        firstName: 'Alex',
        role: UserRole.Trainer,
        token: 'trainer-token'
      };
      accountServiceMock.login.and.returnValue(of({ success: true, message: 'ok', data: trainerUser }));
      const localStorageSpy = spyOn(localStorage, 'setItem');

      component.userLogin('trainer@fitcast.com', 'secret');

      expect(accountServiceMock.login).toHaveBeenCalledWith({
        email: 'trainer@fitcast.com',
        password: 'secret'
      });
      expect(localStorageSpy).toHaveBeenCalledWith('token', 'trainer-token');
      expect(accountServiceMock.currentUser.set).toHaveBeenCalledWith(trainerUser);
      expect(toastServiceSpy.showSuccess).toHaveBeenCalledWith('Welcome back', 'Taking you to your clients.');
      expect(routerSpy.navigateByUrl).toHaveBeenCalledWith('client-info');
    });
  });

  describe('error handling behavior', () => {
    it('shows API error toast when login request fails', () => {
      accountServiceMock.login.and.returnValue(
        throwError(() => ({ error: { message: 'Invalid credentials' } }))
      );

      component.userLogin('trainer@fitcast.com', 'wrong-password');

      expect(toastServiceSpy.showError).toHaveBeenCalledWith("Couldn't log in", 'Invalid credentials');
      expect(routerSpy.navigateByUrl).not.toHaveBeenCalled();
    });
  });

  describe('documentation: how these tests operate', () => {
    it('uses service spies to test component decision logic without real HTTP calls', () => {
      accountServiceMock.login.and.returnValue(
        of({
          success: true,
          message: 'ok',
          data: { id: 9, firstName: 'Casey', role: UserRole.Trainer, token: 't' }
        })
      );

      component.userLogin('trainer@fitcast.com', 'secret');

      // The component logic decides which toast to show after the service responds.
      expect(accountServiceMock.login).toHaveBeenCalled();
      expect(toastServiceSpy.showSuccess).toHaveBeenCalled();
    });
  });
});
