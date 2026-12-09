import { Component, inject, OnInit } from '@angular/core';
import { PaymentService } from '../services/payment.service';
import { Table, TableModule } from 'primeng/table';
import { CommonModule } from '@angular/common';
import { ButtonModule } from 'primeng/button';
import { SpinnerComponent } from '../spinner/spinner.component';
import { InputTextModule } from 'primeng/inputtext';
import { Dialog } from 'primeng/dialog';
import { FormsModule } from '@angular/forms';
import { AutoCompleteModule } from 'primeng/autocomplete';
import { DatePicker } from 'primeng/datepicker';
import { InputNumberModule } from 'primeng/inputnumber';
import { TagModule } from 'primeng/tag';
import { SelectModule } from 'primeng/select';
import { SelectButtonModule } from 'primeng/selectbutton';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { PaymentResponseDto } from '../models/dtos/payment-response-dto';
import { AccountService } from '../services/account.service';
import { ClientService } from '../services/client.service';
import { ToastService } from '../services/toast.service';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { TrainerService } from '../services/trainer.service';
import { TooltipModule } from 'primeng/tooltip';
import { parseDateOnly, toDateOnlyString } from '../helpers/date-only-helpers';
import { ConfirmationService, MenuItem, SelectItem } from 'primeng/api';
import { Menu, MenuModule } from 'primeng/menu';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { PageHeaderComponent } from '../shared/page-header/page-header.component';
import { EmptyStateComponent } from '../shared/empty-state/empty-state.component';

interface EditedPayment {
  id: number;
  clientName: string;
  amount: number;
  currency: string;
  numberOfSessions: number;
  paymentDate: Date;
  confirmed: boolean;
}

@Component({
  selector: 'app-client-payments',
  imports: [TableModule, CommonModule, ButtonModule, SpinnerComponent, InputTextModule,
     Dialog, FormsModule, AutoCompleteModule, DatePicker, InputNumberModule, TagModule, SelectModule,
     SelectButtonModule, ToggleSwitchModule, IconFieldModule, InputIconModule, TooltipModule,
     MenuModule, ConfirmDialogModule, PageHeaderComponent, EmptyStateComponent],
  providers: [ConfirmationService],
  templateUrl: './client-payments.component.html'
})
export class ClientPaymentsComponent implements OnInit {
  paymentService = inject(PaymentService);
  accountService = inject(AccountService);
  clientService = inject(ClientService);
  trainerService = inject(TrainerService);
  toastService = inject(ToastService);
  confirmationService = inject(ConfirmationService);

  addDialogVisible: boolean = false;
  editDialogVisible: boolean = false;
  autoPaymentSettingVisible: boolean = false;

  currentUserId: number = 0;
  clients: {id: number, name: string}[] = [];
  paymentStatuses: {label: string, value: boolean}[] = [];
  selectedClient: {id: number, name: string} = {id: 0, name: ""};
  selectedStatus: {name: string, value: boolean} | null = null;
  automaticPaymentsChecked: boolean = false;

  autoPaymentInfoText: string = "";
  amount: number = 0;
  currency: string = 'GBP';
  numberOfSessions: number = 1;
  paymentDate: Date | null = null;

  payments : PaymentResponseDto[] | null = null;
  filteredPayments: PaymentResponseDto[] = [];
  editedPayment: EditedPayment | null = null;

  searchTerm: string = "";
  statusFilter: boolean | null = null;
  isSorted: boolean = false;
  firstRowIndex: number = 0;
  rowsPerPage: number = 10;
  rowMenuItems: MenuItem[] = [];
  pageMenuItems: MenuItem[] = [];
  statusFilterOptions: SelectItem[] = [];
  periodOptions: SelectItem[] = [
    { label: 'All', value: 'all' },
    { label: 'Month', value: 'month' }
  ];

  // The first of the month being shown, or null to show every payment
  selectedPaymentMonth: Date | null = null;

  ngOnInit(): void {
    this.currentUserId = this.accountService.currentUser()?.id ?? 0;
    this.gatherClientNames();
    this.gatherAllTrainerPayments();
    this.getAutoPaymentSettingStatus();
    this.setAutoPaymentInfoText();
    this.paymentStatuses = [
      {label: 'Paid', value: true},
      {label: 'Pending', value: false}
    ];
    this.statusFilterOptions = [
      {label: 'All statuses', value: null},
      ...this.paymentStatuses
    ];
    this.pageMenuItems = [
      { label: 'Hide removed clients\' payments', icon: 'pi pi-eye-slash', command: () => this.confirmFilterClientPayments() }
    ];
  }

  clear(table: Table) {
    table.clear();
    this.searchTerm = "";
    this.statusFilter = null;
    this.isSorted = false;
    this.firstRowIndex = 0;
    this.gatherAllTrainerPayments();
  }

  onSortChange() {
    this.isSorted = true;
  }

  get canClearFilters(): boolean {
    return this.isSorted || this.searchTerm.trim() !== '' || this.statusFilter !== null;
  }

  get displayedPayments(): PaymentResponseDto[] {
    if (!this.payments) return [];
    if (!this.selectedPaymentMonth) return this.payments;

    const month = this.selectedPaymentMonth;
    return this.payments.filter((payment) => {
      const paymentDate = parseDateOnly(payment.paymentDate);
      return paymentDate.getFullYear() === month.getFullYear() && paymentDate.getMonth() === month.getMonth();
    });
  }

  applyFilters() {
    const search = this.searchTerm.trim().toLowerCase();
    this.filteredPayments = this.displayedPayments.filter(payment =>
      (search === '' || payment.clientName.toLowerCase().includes(search))
      && (this.statusFilter === null || payment.confirmed === this.statusFilter));
    this.firstRowIndex = 0;
  }

  get periodMode(): string {
    return this.selectedPaymentMonth ? 'month' : 'all';
  }

  onPeriodModeChange(mode: string) {
    if (mode === 'month') {
      this.showCurrentPaymentMonth();
    } else {
      this.showAllPayments();
    }
  }

  showAllPayments(): void {
    this.selectedPaymentMonth = null;
    this.applyFilters();
  }

  showCurrentPaymentMonth(): void {
    const today = new Date();
    this.selectedPaymentMonth = new Date(today.getFullYear(), today.getMonth(), 1);
    this.applyFilters();
  }

  onPaymentMonthSelect(date: Date): void {
    this.selectedPaymentMonth = new Date(date.getFullYear(), date.getMonth(), 1);
    this.applyFilters();
  }

  goToPreviousPaymentMonth(): void {
    if (!this.selectedPaymentMonth) return;
    this.selectedPaymentMonth = new Date(this.selectedPaymentMonth.getFullYear(), this.selectedPaymentMonth.getMonth() - 1, 1);
    this.applyFilters();
  }

  goToNextPaymentMonth(): void {
    if (!this.selectedPaymentMonth) return;
    this.selectedPaymentMonth = new Date(this.selectedPaymentMonth.getFullYear(), this.selectedPaymentMonth.getMonth() + 1, 1);
    this.applyFilters();
  }

  getPaymentSummary(): string {
    const payments = this.displayedPayments;
    const period = this.selectedPaymentMonth
      ? this.selectedPaymentMonth.toLocaleDateString('en-GB', { month: 'long', year: 'numeric' })
      : 'All time';
    const parts = [period, `${payments.length} payment${payments.length === 1 ? '' : 's'}`];

    const total = this.sumAmounts(payments);
    if (total !== null) {
      parts.push(`${total} total`);
    }
    return parts.join(' · ');
  }

  getPaidAndPendingLabel(): string | null {
    const currency = this.getSingleCurrency(this.filteredPayments);
    if (this.filteredPayments.length === 0 || currency === null) return null;

    const paid = this.filteredPayments.filter(payment => payment.confirmed).reduce((sum, payment) => sum + payment.amount, 0);
    const pending = this.filteredPayments.filter(payment => !payment.confirmed).reduce((sum, payment) => sum + payment.amount, 0);
    return `Paid ${this.formatAmount(paid, currency)} · Pending ${this.formatAmount(pending, currency)}`;
  }

  getResultCountLabel(): string {
    const total = this.filteredPayments.length;
    if (total === 0) return 'No results';

    const firstShown = this.firstRowIndex + 1;
    const lastShown = Math.min(this.firstRowIndex + this.rowsPerPage, total);
    return `Showing ${firstShown}–${lastShown} of ${total}`;
  }

  openRowMenu(event: MouseEvent, menu: Menu, payment: PaymentResponseDto) {
    this.rowMenuItems = [
      { label: 'Edit payment', icon: 'pi pi-pencil', command: () => this.openEditDialog(payment) },
      { separator: true },
      { label: 'Delete payment', icon: 'pi pi-trash', styleClass: 'menu-item-danger', command: () => this.confirmDelete(payment) }
    ];
    menu.toggle(event);
  }

  openEditDialog(payment: PaymentResponseDto) {
    this.editedPayment = {
      id: payment.id,
      clientName: payment.clientName,
      amount: payment.amount,
      currency: payment.currency || 'GBP',
      numberOfSessions: payment.numberOfSessions,
      paymentDate: parseDateOnly(payment.paymentDate),
      confirmed: payment.confirmed
    };
    this.editDialogVisible = true;
  }

  savePaymentEdit() {
    const payment = this.editedPayment;
    if (!payment || !payment.amount || payment.amount <= 0 || !payment.numberOfSessions || payment.numberOfSessions <= 0
      || !payment.paymentDate || !payment.currency || payment.currency.trim() === '') {
      this.toastService.showError("Couldn't update payment", 'Check every field is filled in correctly.');
      return;
    }

    const updatedPayment = {
      id: payment.id,
      amount: payment.amount,
      currency: payment.currency.trim().toUpperCase(),
      numberOfSessions: payment.numberOfSessions,
      paymentDate: toDateOnlyString(payment.paymentDate),
      confirmed: payment.confirmed
    };
    this.paymentService.updatePaymentInfo(updatedPayment).subscribe({
      next: (response) => {
        this.editDialogVisible = false;
        this.toastService.showSuccess('Payment updated', response.message);
        this.gatherAllTrainerPayments();
      },
      error: (response) => {
        this.toastService.showError("Couldn't update payment", response.error.message);
      }
    })
  }

  confirmDelete(payment: PaymentResponseDto) {
    this.confirmationService.confirm({
      header: `Delete ${payment.clientName}'s payment?`,
      message: `The ${this.formatAmount(payment.amount, payment.currency)} payment is removed from your records. This can't be undone.`,
      acceptLabel: 'Delete payment',
      rejectLabel: 'Cancel',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', outlined: true },
      accept: () => this.onRowDelete(payment.id)
    });
  }

  onRowDelete(paymentId: number){
    this.paymentService.deleteTrainerPayment(paymentId).subscribe({
      next: (response) => {
        this.gatherAllTrainerPayments();
        this.toastService.showSuccess('Payment removed', response.message);
      },
      error: (response) => {
        this.toastService.showError("Couldn't remove payment", response.error.message);
      }
    })
  }

  addNewPayment(selectedClientId: number, paymentAmount: number, numberOfSessions: number, paymentDate : Date, selectedStatus : {name: string, value: boolean} | null){
    if(!this.validatePaymentAddFields(selectedClientId, paymentAmount, numberOfSessions, paymentDate, selectedStatus)){
      return;
    }

    var paymentInformation = {
      clientId: selectedClientId,
      amount: paymentAmount,
      numberOfSessions: numberOfSessions,
      paymentDate: this.formatDateForApi(paymentDate),
      confirmed: selectedStatus?.value ?? false
    }

    this.paymentService.addTrainerPayment(paymentInformation).subscribe({
      next: (response) => {
        this.toastService.showSuccess('Payment added', response.message)
        this.addDialogVisible = false;
        this.gatherAllTrainerPayments();
        this.resetForm();
      },
      error: (response) => {
        this.toastService.showError("Couldn't add payment", response.error.message)
      }
    })
  }

  automaticPaymentsSettingSave(){
    this.trainerService.updateTrainerPaymentSetting(this.automaticPaymentsChecked ).subscribe({
      next: (response) => {
        this.autoPaymentSettingVisible = false;
        this.toastService.showSuccess('Payment setting updated', response.message)
      },
      error: (response) => {
        this.toastService.showError("Couldn't update payment setting", response.error.message)
      }
    })
  }

  confirmFilterClientPayments() {
    this.confirmationService.confirm({
      header: 'Hide removed clients\' payments?',
      message: 'Payments from clients you have deleted are taken off this list. Your other payments stay as they are.',
      acceptLabel: 'Hide payments',
      rejectLabel: 'Cancel',
      rejectButtonProps: { severity: 'secondary', outlined: true },
      accept: () => this.filterClientPayments()
    });
  }

  filterClientPayments(){
    this.paymentService.filterOldClientPayments().subscribe({
      next: (response) => {
        if(response.data === 0) {
          this.toastService.showNeutral('Nothing to filter', response.message);
        }
        else {
          this.toastService.showSuccess('Old payments filtered', response.message);
          this.gatherAllTrainerPayments();
        }
      },
      error: (response) => {
        this.toastService.showError("Couldn't filter payments", response.error.message);
      }
    })
  }

  resetForm() {
    this.selectedClient = {id: 0, name: ""};
    this.selectedStatus = null;
    this.amount = 0;
    this.numberOfSessions = 1;
    this.paymentDate = null;
  }

  showDialogForAdd() {
    this.addDialogVisible = true;
  }

  showDialogForAutoPaymentSetting(){
    this.getAutoPaymentSettingStatus();
    this.autoPaymentSettingVisible = true;
  }

  gatherAllTrainerPayments(){
    this.paymentService.getTrainerPayments().subscribe({
      next: (response) => {
        this.payments = response.data ?? [];
        this.applyFilters();
      },
      error: (response) => {
        this.toastService.showError("Couldn't load payments", response.error.message);
      }
    })
  }

  gatherClientNames(){
    this.clientService.gatherClientNames().subscribe({
      next: (response) => {
        this.clients = response
      }
    });
  }

  getAutoPaymentSettingStatus(){
    this.trainerService.getAutoPaymentSettingStatus().subscribe({
      next: (response) => {
        this.automaticPaymentsChecked = response.data;
      }
    })
  }

  setAutoPaymentInfoText(){
    this.autoPaymentInfoText = "When a client finishes their session block, a pending payment is created for them " +
    "automatically, ready for you to adjust, confirm or delete.";
  }

  getActivities(isConfirmed : boolean) : 'success' | 'warn' {
    return isConfirmed ? 'success' : 'warn';
  }

  getActivityLabel(isConfirmed: boolean) : string {
    return isConfirmed ? 'Paid' : 'Pending';
  }

  formatDateForApi(date: Date | undefined): string {
    if (!date) return '';

    const day = date.getDate().toString().padStart(2, '0');
    const month = (date.getMonth() + 1).toString().padStart(2, '0');
    const year = date.getFullYear();

    return `${year}/${month}/${day}`;
  }

  validatePaymentAddFields(selectedClientId: number, paymentAmount: number, numberOfSessions: number, paymentDate: Date, selectedStatus: {name: string, value: boolean} | null): boolean {
    if(!selectedClientId || selectedClientId === 0){
      this.toastService.showError("Couldn't add payment", 'Select a client from the list.');
      return false;
    }

    if(!paymentAmount || paymentAmount === null || paymentAmount <= 0){
      this.toastService.showError("Couldn't add payment", 'Enter a payment amount above zero.');
      return false;
    }

    if(!numberOfSessions || numberOfSessions === null || numberOfSessions <= 0){
      this.toastService.showError("Couldn't add payment", 'Enter the number of sessions paid for.');
      return false;
    }

    if(!paymentDate){
      this.toastService.showError("Couldn't add payment", 'Choose a payment date.');
      return false;
    }

    if(!selectedStatus || selectedStatus === null){
      this.toastService.showError("Couldn't add payment", 'Choose whether the payment is paid or pending.');
      return false;
    }

    return true;
  }

  getInitials(clientName: string): string {
    return (clientName?.charAt(0) ?? '').toUpperCase();
  }

  // Totals only make sense in one currency, so mixed-currency lists show none
  private sumAmounts(payments: PaymentResponseDto[]): string | null {
    if (payments.length === 0) return null;

    const currency = this.getSingleCurrency(payments);
    if (currency === null) return null;

    const total = payments.reduce((sum, payment) => sum + payment.amount, 0);
    return this.formatAmount(total, currency);
  }

  private getSingleCurrency(payments: PaymentResponseDto[]): string | null {
    const currencies = new Set(payments.map(payment => payment.currency || 'GBP'));
    if (currencies.size !== 1) return null;
    return [...currencies][0];
  }

  private formatAmount(amount: number, currency: string): string {
    try {
      return new Intl.NumberFormat('en-GB', { style: 'currency', currency: currency || 'GBP' }).format(amount);
    } catch {
      return `${currency} ${amount.toFixed(2)}`;
    }
  }
}
