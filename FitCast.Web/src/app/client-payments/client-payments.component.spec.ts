import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { Confirmation, ConfirmationService } from 'primeng/api';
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
  let toastServiceSpy: jasmine.SpyObj<ToastService>;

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
        ConfirmationService,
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
    toastServiceSpy = TestBed.inject(ToastService) as jasmine.SpyObj<ToastService>;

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
      expect(component.getActivityLabel(true)).toBe('Paid');
      expect(component.getActivities(true)).toBe('success');
      expect(component.getActivityLabel(false)).toBe('Pending');
      expect(component.getActivities(false)).toBe('warn');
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

  describe('search and status filters', () => {
    const pendingRow = { ...paymentRow, id: 2, clientName: 'Sam', amount: 80, confirmed: false };

    beforeEach(() => {
      component.payments = [paymentRow, pendingRow];
    });

    it('applyFilters matches the client name, ignoring case', () => {
      component.searchTerm = ' sa ';

      component.applyFilters();

      expect(component.filteredPayments.map(payment => payment.id)).toEqual([2]);
      expect(component.canClearFilters).toBeTrue();
    });

    it('applyFilters keeps only the chosen status', () => {
      component.statusFilter = true;

      component.applyFilters();

      expect(component.filteredPayments.map(payment => payment.id)).toEqual([1]);
      expect(component.canClearFilters).toBeTrue();
    });

    it('clear() resets the search, status and sorting', () => {
      component.searchTerm = 'sam';
      component.statusFilter = false;
      component.isSorted = true;

      component.clear({ clear: jasmine.createSpy('clear') } as any);

      expect(component.searchTerm).toBe('');
      expect(component.statusFilter).toBeNull();
      expect(component.isSorted).toBeFalse();
      expect(component.canClearFilters).toBeFalse();
    });

    it('the period switch moves between all payments and the current month', () => {
      component.onPeriodModeChange('month');
      expect(component.periodMode).toBe('month');

      component.onPeriodModeChange('all');
      expect(component.periodMode).toBe('all');
      expect(component.selectedPaymentMonth).toBeNull();
    });
  });

  describe('summaries', () => {
    const pendingRow = { ...paymentRow, id: 2, clientName: 'Sam', amount: 80, confirmed: false };

    it('getPaymentSummary shows the period, the count and the total', () => {
      component.payments = [paymentRow, pendingRow];

      expect(component.getPaymentSummary()).toBe('All time · 2 payments · £200.00 total');
    });

    it('getPaymentSummary names the selected month', () => {
      component.payments = [paymentRow, pendingRow];
      component.onPaymentMonthSelect(new Date(2026, 3, 1));

      expect(component.getPaymentSummary()).toBe('April 2026 · 2 payments · £200.00 total');
    });

    it('getPaymentSummary leaves the total out for mixed currencies', () => {
      component.payments = [paymentRow, { ...pendingRow, currency: 'EUR' }];

      expect(component.getPaymentSummary()).toBe('All time · 2 payments');
    });

    it('getPaidAndPendingLabel splits the filtered payments by status', () => {
      component.payments = [paymentRow, pendingRow];
      component.applyFilters();

      expect(component.getPaidAndPendingLabel()).toBe('Paid £120.00 · Pending £80.00');
    });

    it('getPaidAndPendingLabel is empty when nothing is shown', () => {
      component.payments = [];
      component.applyFilters();

      expect(component.getPaidAndPendingLabel()).toBeNull();
    });

    it('getResultCountLabel shows the rows on the current page', () => {
      component.payments = Array.from({ length: 12 }, (_, index) => ({ ...paymentRow, id: index + 1 }));
      component.applyFilters();
      component.firstRowIndex = 10;

      expect(component.getResultCountLabel()).toBe('Showing 11–12 of 12');
    });
  });

  describe('edit payment dialog', () => {
    it('opens on a copy of the payment with its date as a Date', () => {
      component.openEditDialog(paymentRow);

      expect(component.editDialogVisible).toBeTrue();
      expect(component.editedPayment?.amount).toBe(120);
      expect(component.editedPayment?.paymentDate).toEqual(new Date(2026, 3, 14));
    });

    it('saving sends the edited payment with an upper-case currency and reloads the payments', () => {
      component.openEditDialog(paymentRow);
      component.editedPayment!.amount = 150;
      component.editedPayment!.currency = ' eur ';

      component.savePaymentEdit();

      expect(paymentServiceSpy.updatePaymentInfo).toHaveBeenCalledWith({
        id: 1,
        amount: 150,
        currency: 'EUR',
        numberOfSessions: 4,
        paymentDate: '2026-04-14',
        confirmed: true
      });
      expect(component.editDialogVisible).toBeFalse();
      expect(paymentServiceSpy.getTrainerPayments).toHaveBeenCalledTimes(2);
    });

    it('does not save an amount of zero', () => {
      component.openEditDialog(paymentRow);
      component.editedPayment!.amount = 0;

      component.savePaymentEdit();

      expect(paymentServiceSpy.updatePaymentInfo).not.toHaveBeenCalled();
      expect(toastServiceSpy.showError).toHaveBeenCalledWith("Couldn't update payment", 'Check every field is filled in correctly.');
    });
  });

  describe('confirm dialogs', () => {
    let confirmation: Confirmation | undefined;

    beforeEach(() => {
      const confirmationService = TestBed.inject(ConfirmationService);
      confirmation = undefined;
      spyOn(confirmationService, 'confirm').and.callFake((options: Confirmation) => {
        confirmation = options;
        return confirmationService;
      });
    });

    it('asks before deleting a payment and deletes it once accepted', () => {
      component.confirmDelete(paymentRow);

      expect(confirmation?.header).toBe("Delete Alex's payment?");
      expect(paymentServiceSpy.deleteTrainerPayment).not.toHaveBeenCalled();

      confirmation?.accept?.();

      expect(paymentServiceSpy.deleteTrainerPayment).toHaveBeenCalledWith(1);
    });

    it('asks before hiding removed clients\' payments and hides them once accepted', () => {
      component.confirmFilterClientPayments();

      expect(paymentServiceSpy.filterOldClientPayments).not.toHaveBeenCalled();

      confirmation?.accept?.();

      expect(paymentServiceSpy.filterOldClientPayments).toHaveBeenCalled();
      expect(paymentServiceSpy.getTrainerPayments).toHaveBeenCalledTimes(2);
    });

    it('the page menu offers hiding removed clients\' payments', () => {
      component.pageMenuItems[0].command?.({});

      expect(confirmation?.header).toBe('Hide removed clients\' payments?');
    });
  });

  describe('avatar helpers', () => {
    it('getInitials uses the first letter of the client name', () => {
      expect(component.getInitials('Alex')).toBe('A');
    });
  });

  describe('documentation: how these simple table tests work', () => {
    it('verifies mapped table rows and helper outputs through component state', () => {
      component.clients = [{ id: 7, name: 'Alex' }];
      component.gatherAllTrainerPayments();

      expect((component.payments as any[])?.[0]?.clientName).toBe('Alex');
      expect(component.getActivityLabel(component.payments?.[0].confirmed ?? false)).toBe('Paid');
    });
  });
});
