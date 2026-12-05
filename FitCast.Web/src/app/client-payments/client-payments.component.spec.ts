import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { AccountService } from '../services/account.service';
import { ClientService } from '../services/client.service';
import { PaymentService } from '../services/payment.service';
import { ToastService } from '../services/toast.service';
import { TrainerService } from '../services/trainer.service';
import { PaymentResponseDto } from '../models/dtos/payment-response-dto';

import { ClientPaymentsComponent } from './client-payments.component';

describe('ClientPaymentsComponent', () => {
  let component: ClientPaymentsComponent;
  let paymentServiceSpy: jasmine.SpyObj<PaymentService>;
  let clientServiceSpy: jasmine.SpyObj<ClientService>;

  const paymentRow: PaymentResponseDto = {
    id: 1,
    clientId: 7,
    clientName: 'Alex',
    amount: 120,
    currency: 'GBP',
    numberOfSessions: 4,
    paymentDate: '2026-04-14',
    confirmed: true
  };

  beforeEach(() => {
    paymentServiceSpy = jasmine.createSpyObj<PaymentService>('PaymentService', [
      'getTrainerPayments',
      'updatePaymentInfo',
      'deleteTrainerPayment',
      'addTrainerPayment',
      'filterOldClientPayments'
    ]);
    paymentServiceSpy.getTrainerPayments.and.returnValue(of({ success: true, message: 'ok', data: [paymentRow] }));
    paymentServiceSpy.updatePaymentInfo.and.returnValue(of({ success: true, message: 'updated' }));
    paymentServiceSpy.deleteTrainerPayment.and.returnValue(of({ success: true, message: 'deleted' }));
    paymentServiceSpy.addTrainerPayment.and.returnValue(of({ success: true, message: 'added' }));
    paymentServiceSpy.filterOldClientPayments.and.returnValue(of({ success: true, message: 'filtered', data: 1 }));

    clientServiceSpy = jasmine.createSpyObj<ClientService>('ClientService', ['gatherClientNames']);
    clientServiceSpy.gatherClientNames.and.returnValue(of([{ id: 7, name: 'Alex' }]));

    TestBed.configureTestingModule({
      providers: [
        { provide: PaymentService, useValue: paymentServiceSpy },
        { provide: ClientService, useValue: clientServiceSpy },
        { provide: AccountService, useValue: { currentUser: jasmine.createSpy('currentUser').and.returnValue({ id: 3 }) } },
        { provide: ToastService, useValue: jasmine.createSpyObj<ToastService>('ToastService', ['showSuccess', 'showError', 'showNeutral']) },
        {
          provide: TrainerService,
          useValue: jasmine.createSpyObj<TrainerService>('TrainerService', [
            'updateTrainerPaymentSetting',
            'getAutoPaymentSettingStatus'
          ])
        }
      ]
    });

    const trainerService = TestBed.inject(TrainerService) as jasmine.SpyObj<TrainerService>;
    trainerService.updateTrainerPaymentSetting.and.returnValue(of({ success: true, message: 'updated' }));
    trainerService.getAutoPaymentSettingStatus.and.returnValue(of({ success: true, message: 'ok', data: false }));

    // Instantiate without template rendering to keep tests focused on table logic.
    component = TestBed.runInInjectionContext(() => new ClientPaymentsComponent());
    component.ngOnInit();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  describe('table data behavior', () => {
    it('loads client names and payment rows with their server-provided client name on init', () => {
      expect(clientServiceSpy.gatherClientNames).toHaveBeenCalled();
      expect(paymentServiceSpy.getTrainerPayments).toHaveBeenCalled();
      expect(component.payments?.length).toBe(1);
      expect((component.payments as any[])?.[0]?.clientName).toBe('Alex');
    });

    it('shows the client name the server sends, including its removed client placeholder', () => {
      paymentServiceSpy.getTrainerPayments.and.returnValue(
        of({ success: true, message: 'ok', data: [{ ...paymentRow, clientId: null, clientName: 'Removed Client' }] })
      );

      component.gatherAllTrainerPayments();

      expect(component.payments?.[0]?.clientName).toBe('Removed Client');
    });

    it('clear() resets table filters and reloads the payments', () => {
      const tableClearSpy = jasmine.createSpy('clear');

      component.clear({ clear: tableClearSpy } as any);

      expect(tableClearSpy).toHaveBeenCalled();
      expect(paymentServiceSpy.getTrainerPayments).toHaveBeenCalledTimes(2);
    });
  });

  describe('status helpers', () => {
    it('returns correct status label and severity values', () => {
      expect(component.getActivityLabel(true)).toBe('Confirmed');
      expect(component.getActivities(true)).toBe('success');
      expect(component.getActivityLabel(false)).toBe('Pending');
      expect(component.getActivities(false)).toBe('info');
    });
  });

  describe('month filter', () => {
    const april = { ...paymentRow, id: 2, paymentDate: '2026-04-30' };
    const may = { ...paymentRow, id: 3, paymentDate: '2026-05-01' };

    it('displayedPayments returns every payment when All is selected', () => {
      component.payments = [april, may];
      component.showAllPayments();

      expect(component.displayedPayments.length).toBe(2);
    });

    it('displayedPayments only keeps the selected month, including its last day', () => {
      component.payments = [april, may];
      component.onPaymentMonthSelect(new Date(2026, 3, 18));

      const displayed = component.displayedPayments;

      expect(displayed.length).toBe(1);
      expect(displayed[0].id).toBe(2);
    });

    it('the month arrows step one month at a time', () => {
      component.payments = [april, may];
      component.onPaymentMonthSelect(new Date(2026, 3, 1));

      component.goToNextPaymentMonth();
      expect(component.displayedPayments.map(p => p.id)).toEqual([3]);

      component.goToPreviousPaymentMonth();
      expect(component.displayedPayments.map(p => p.id)).toEqual([2]);
    });

    it('Month starts from the current month', () => {
      const today = new Date();

      component.showCurrentPaymentMonth();

      expect(component.selectedPaymentMonth).toEqual(new Date(today.getFullYear(), today.getMonth(), 1));
    });
  });

  describe('avatar helpers', () => {
    it('getInitials uses the first letter of the client name', () => {
      expect(component.getInitials('Alex')).toBe('A');
    });

    it('getAvatarColorClass assigns the same colour to the same starting letter', () => {
      expect(component.getAvatarColorClass('Amanda')).toBe(component.getAvatarColorClass('Aaron'));
    });

    it('getAvatarColorClass spreads early vs late alphabet names across different colours', () => {
      expect(component.getAvatarColorClass('Amanda')).not.toBe(component.getAvatarColorClass('Zoe'));
    });
  });

  describe('documentation: how these simple table tests work', () => {
    it('verifies mapped table rows and helper outputs through component state', () => {
      component.clients = [{ id: 7, name: 'Alex' }];
      component.gatherAllTrainerPayments();

      expect((component.payments as any[])?.[0]?.clientName).toBe('Alex');
      expect(component.getActivityLabel(component.payments?.[0].confirmed ?? false)).toBe('Confirmed');
    });
  });
});
