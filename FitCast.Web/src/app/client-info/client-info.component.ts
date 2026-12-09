import { Component, inject, OnInit } from '@angular/core';
import { Table, TableModule } from 'primeng/table';
import { CommonModule } from '@angular/common';
import { ClientService } from '../services/client.service';
import { ClientResponseDto } from '../models/dtos/client-response-dto';
import { ConfirmationService, MenuItem, SelectItem } from 'primeng/api';
import { TagModule } from 'primeng/tag';
import { SelectModule } from 'primeng/select';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { FormsModule } from '@angular/forms';
import { Dialog } from 'primeng/dialog';
import { SpinnerComponent } from "../spinner/spinner.component";
import { AccountService } from '../services/account.service';
import { ToastService } from '../services/toast.service';
import { InputNumberModule } from 'primeng/inputnumber';
import { NotificationService } from '../services/notification.service';
import { TooltipModule } from 'primeng/tooltip';
import { WorkoutService } from '../services/workout.service';
import { ClientUpdateDto } from '../models/dtos/client-update-dto';
import { BookingService } from '../services/booking.service';
import { BookedSessionSlotViewDto } from '../models/dtos/booked-session-slot-view-dto';
import { toDateOnlyString } from '../helpers/date-only-helpers';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { DrawerModule } from 'primeng/drawer';
import { TextareaModule } from 'primeng/textarea';
import { Menu, MenuModule } from 'primeng/menu';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { PageHeaderComponent } from '../shared/page-header/page-header.component';
import { EmptyStateComponent } from '../shared/empty-state/empty-state.component';

@Component({
  selector: 'app-client-info',
  imports: [TableModule, CommonModule, TagModule, SelectModule, ButtonModule, InputTextModule, FormsModule,
     Dialog, SpinnerComponent, InputNumberModule, TooltipModule, IconFieldModule, InputIconModule,
     DrawerModule, TextareaModule, MenuModule, ConfirmDialogModule, PageHeaderComponent, EmptyStateComponent],
  providers: [ConfirmationService],
  templateUrl: './client-info.component.html'
})
export class ClientInfoComponent implements OnInit {
  private clientService = inject(ClientService);
  private workoutService = inject(WorkoutService);
  private toastService = inject(ToastService);
  private accountService = inject(AccountService);
  private notificationService = inject(NotificationService);
  private bookingService = inject(BookingService);
  private confirmationService = inject(ConfirmationService);

  clients: ClientResponseDto[] | null = null;
  filteredClients: ClientResponseDto[] = [];
  searchTerm: string = "";
  isSorted: boolean = false;
  firstRowIndex: number = 0;
  rowsPerPage: number = 10;
  rowMenuItems: MenuItem[] = [];

  bookedSessionConfirmVisible: boolean = false;
  bookedSessionsToday: BookedSessionSlotViewDto[] = [];
  pendingQuickAddClient: ClientResponseDto | null = null;
  activityStatuses!: SelectItem[];
  currentUserId: number = 0;

  trainerId : number = 0;
  addDialogVisible: boolean = false;
  newClientName : string = "";
  newActivity: boolean = true;
  newTotalBlockSessions : number = 0;

  editDialogVisible: boolean = false;
  editedClient: ClientUpdateDto | null = null;

  readonly notesMaxLength = 2000;
  notesDrawerVisible: boolean = false;
  discardNotesDialogVisible: boolean = false;
  notesClientId: number | null = null;
  notesDraft: string = "";
  savingNotes: boolean = false;

  ngOnInit() {
      this.currentUserId = this.accountService.currentUser()?.id ?? 0;
      this.getClients();
      this.activityStatuses = [
      {label: 'Active', value: true},
      {label: 'Inactive', value: false}
  ];
  }

  clear(table: Table) {
    table.clear();
    this.searchTerm = "";
    this.isSorted = false;
    this.firstRowIndex = 0;
    this.getClients();
  }

  onSortChange() {
    this.isSorted = true;
  }

  applySearch() {
    const search = this.searchTerm.trim().toLowerCase();
    this.filteredClients = (this.clients ?? []).filter(client =>
      search === '' || client.firstName.toLowerCase().includes(search));
    this.firstRowIndex = 0;
  }

  get canClearFilters(): boolean {
    return this.isSorted || this.searchTerm.trim() !== '';
  }

  getRosterSummary(): string {
    const total = this.clients?.length ?? 0;
    const active = this.clients?.filter(client => client.isActive).length ?? 0;
    return `${total} client${total === 1 ? '' : 's'} · ${active} active`;
  }

  getResultCountLabel(): string {
    const total = this.filteredClients.length;
    if (total === 0) return 'No results';

    const firstShown = this.firstRowIndex + 1;
    const lastShown = Math.min(this.firstRowIndex + this.rowsPerPage, total);
    return `Showing ${firstShown}–${lastShown} of ${total}`;
  }

  openRowMenu(event: MouseEvent, menu: Menu, client: ClientResponseDto) {
    this.rowMenuItems = [
      { label: 'Edit client', icon: 'pi pi-pencil', command: () => this.openEditDialog(client) },
      { label: 'Client notes', icon: 'pi pi-file-edit', command: () => this.openNotes(client) },
      { label: 'Quick add session', icon: 'pi pi-bolt', command: () => this.onQuickAddForClient(client) },
      { separator: true },
      { label: 'Delete client', icon: 'pi pi-trash', styleClass: 'menu-item-danger', command: () => this.confirmDelete(client) }
    ];
    menu.toggle(event);
  }

  openEditDialog(client: ClientResponseDto) {
    this.editedClient = {
      id: client.id,
      firstName: client.firstName,
      isActive: client.isActive,
      currentBlockSession: client.currentBlockSession,
      totalBlockSessions: client.totalBlockSessions
    };
    this.editDialogVisible = true;
  }

  saveClientEdit() {
    const client = this.editedClient;
    if (!client || client.currentBlockSession === null || client.currentBlockSession < 0
      || !client.totalBlockSessions || client.totalBlockSessions <= 0) {
      this.toastService.showError("Couldn't update client", 'Check the session counts are filled in correctly.');
      return;
    }

    this.clientService.updateClient(client).subscribe({
      next: (response) => {
        this.toastService.showSuccess('Client updated', response.message);
        this.notificationService.refreshUnreadCount();
        this.editDialogVisible = false;
        this.getClients();
      },
      error: (response) => {
        this.toastService.showError("Couldn't update client", response.error.message);
      }
    })
  }

  confirmDelete(client: ClientResponseDto) {
    this.confirmationService.confirm({
      header: `Delete ${client.firstName}?`,
      message: 'They will be removed from your clients along with their records. This can\'t be undone.',
      acceptLabel: 'Delete client',
      rejectLabel: 'Cancel',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', outlined: true },
      accept: () => this.onRowDelete(client.id)
    });
  }

  onRowDelete(clientId: number){
    this.clientService.deleteClient(clientId).subscribe({
      next: (response) => {
        this.toastService.showSuccess('Client removed', response.message);
        this.getClients();
      },
      error: (response) => {
        this.toastService.showError("Couldn't remove client", response.error.message);
      }
    })
  }

  addNewClient(clientName: string, totalBlockSessions: number){
    const validationSuccessful = this.validateClientAddFields(clientName, totalBlockSessions);
    if(!validationSuccessful){
      return;
    }

    const newClient = {
      firstName: clientName,
      totalBlockSessions: totalBlockSessions
    }
    this.clientService.addClient(newClient).subscribe({
      next: (response) => {
        this.toastService.showSuccess('Client added', response.message);
        this.addDialogVisible = false;
        this.getClients();
      },
      error: (response) => {
        this.toastService.showError("Couldn't add client", response.error.message)
      }
    })
  }

  getClients(){
    this.clientService.getAllTrainerClients().subscribe({
      next: (response) => {
        this.clients = response.data ?? [];
        this.applySearch();
      }
    })
  }

  showDialogForAdd(){
    this.addDialogVisible = true;
  }

  // ---- Client notes drawer ----

  get notesClient(): ClientResponseDto | null {
    return this.clients?.find(c => c.id === this.notesClientId) ?? null;
  }

  // Compared trimmed, the same way the API stores notes, so whitespace-only edits don't count as changes
  get notesChanged(): boolean {
    if (!this.notesClient) return false;
    const draft = this.notesDraft.trim();
    const saved = (this.notesClient.notes ?? '').trim();
    return draft !== saved;
  }

  // The header button opens the drawer without a client, the row menu opens it on that client
  openNotes(client: ClientResponseDto | null) {
    this.selectNotesClient(client?.id ?? null);
    this.notesDrawerVisible = true;
  }

  selectNotesClient(clientId: number | null) {
    this.notesClientId = clientId;
    this.notesDraft = this.notesClient?.notes ?? '';
  }

  requestCloseNotes() {
    if (this.notesChanged) {
      this.discardNotesDialogVisible = true;
      return;
    }
    this.notesDrawerVisible = false;
  }

  discardNotesChanges() {
    this.discardNotesDialogVisible = false;
    this.notesDrawerVisible = false;
    this.selectNotesClient(this.notesClientId);
  }

  saveNotes() {
    const client = this.notesClient;
    if (!client || !this.notesChanged) return;

    this.savingNotes = true;
    this.clientService.updateClientNotes({ clientId: client.id, notes: this.notesDraft }).subscribe({
      next: (response) => {
        client.notes = this.notesDraft.trim() === '' ? null : this.notesDraft.trim();
        this.notesDraft = client.notes ?? '';
        this.savingNotes = false;
        this.toastService.showSuccess('Notes saved', response.message);
      },
      error: (response) => {
        this.savingNotes = false;
        this.toastService.showError("Couldn't save notes", response.error?.message ?? 'The notes couldn\'t be saved. Please try again.');
      }
    });
  }

  hasNotes(client: ClientResponseDto): boolean {
    return !!client.notes && client.notes.trim() !== '';
  }

  // Checks today's calendar first - a booked session will already be logged by the nightly sync
  onQuickAddForClient(client: ClientResponseDto) {
    this.bookingService.getClientSessionsOnDate(client.id, toDateOnlyString(new Date())).subscribe({
      next: (response) => {
        const bookedSessions = response.data ?? [];

        if (bookedSessions.length === 0) {
          this.submitQuickAdd(client);
          return;
        }

        this.pendingQuickAddClient = client;
        this.bookedSessionsToday = bookedSessions;
        this.bookedSessionConfirmVisible = true;
      },
      error: (response) => {
        this.toastService.showError("Couldn't quick add", response.error?.message ?? 'The client\'s booked sessions couldn\'t be checked.');
      }
    });
  }

  confirmQuickAddDespiteBooking() {
    this.bookedSessionConfirmVisible = false;
    if (this.pendingQuickAddClient) {
      this.submitQuickAdd(this.pendingQuickAddClient);
    }
  }

  formatSessionTime(utcDateTime: string): string {
    return new Date(utcDateTime).toLocaleTimeString('en-GB', { hour: '2-digit', minute: '2-digit' });
  }

  submitQuickAdd(client: ClientResponseDto) {
    this.workoutService.quickAddWorkout(client.id).subscribe({
      next: (response) => {
        this.getClients();
        this.notificationService.refreshUnreadCount();
        this.toastService.showSuccess('Session quick added', response.message);
      },
      error: (response) => {
        this.toastService.showError("Couldn't quick add", response.error.message);
      }
    })
  }

  getActivities(isActive : boolean) : 'success' | 'secondary' {
    return isActive ? 'success' : 'secondary';
  }

  getActivityLabel(isActive: boolean) : string {
    return isActive ? 'Active' : 'Inactive';
  }

  getProgressPercentage(client: ClientResponseDto): number {
    if (!client.totalBlockSessions) return 0;
    return Math.round((client.currentBlockSession / client.totalBlockSessions) * 100);
  }

  isBlockComplete(client: ClientResponseDto): boolean {
    return this.getProgressPercentage(client) >= 100;
  }

  getInitials(client: ClientResponseDto): string {
    const first = client.firstName?.charAt(0) ?? '';
    const second = client.surname?.charAt(0) ?? client.firstName?.charAt(1) ?? '';
    return (first + second).toUpperCase();
  }

  getAddedLabel(createdAt: string): string {
    const diffDays = Math.floor((Date.now() - new Date(createdAt).getTime()) / (1000 * 60 * 60 * 24));

    if (diffDays < 1) return 'Added today';
    if (diffDays < 7) return `Added ${diffDays} day${diffDays === 1 ? '' : 's'} ago`;

    const diffWeeks = Math.floor(diffDays / 7);
    if (diffWeeks < 5) return `Added ${diffWeeks} week${diffWeeks === 1 ? '' : 's'} ago`;

    const diffMonths = Math.floor(diffDays / 30);
    if (diffMonths < 12) return `Added ${diffMonths} month${diffMonths === 1 ? '' : 's'} ago`;

    const diffYears = Math.floor(diffDays / 365);
    return `Added ${diffYears} year${diffYears === 1 ? '' : 's'} ago`;
  }

  validateClientAddFields(clientName: string, totalBlockSessions: number) : boolean {
    if(!clientName || clientName.trim() === ''){
      this.toastService.showError("Couldn't add client", 'Enter the client\'s name.');
      return false;
    }

    if(!totalBlockSessions || totalBlockSessions === null){
      this.toastService.showError("Couldn't add client", 'Enter the number of sessions in the client\'s block.');
      return false;
    }
    return true;
  }

}
