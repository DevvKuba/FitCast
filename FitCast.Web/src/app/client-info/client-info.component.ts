import { Component, inject, OnInit } from '@angular/core';
import { Table, TableModule } from 'primeng/table';
import { CommonModule } from '@angular/common';
import { ClientService } from '../services/client.service';
import { ClientResponseDto } from '../models/dtos/client-response-dto';
import { ConfirmationService, SelectItem } from 'primeng/api';
import { TagModule } from 'primeng/tag';
import { SelectModule } from 'primeng/select';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { FormsModule } from '@angular/forms';
import { Dialog } from 'primeng/dialog';
import { SpinnerComponent } from "../spinner/spinner.component";
import { Ripple } from 'primeng/ripple';
import { AccountService } from '../services/account.service';
import { ToastService } from '../services/toast.service';
import { InputNumberModule } from 'primeng/inputnumber';
import { NotificationService } from '../services/notification.service';
import { Popover, PopoverModule } from 'primeng/popover';
import { TooltipModule } from 'primeng/tooltip';
import { WorkoutService } from '../services/workout.service';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { ClientUpdateDto } from '../models/dtos/client-update-dto';
import { BookingService } from '../services/booking.service';
import { BookedSessionSlotViewDto } from '../models/dtos/booked-session-slot-view-dto';
import { toDateOnlyString } from '../helpers/date-only-helpers';
import { DrawerModule } from 'primeng/drawer';
import { TextareaModule } from 'primeng/textarea';

@Component({
  selector: 'app-client-info',
  imports: [TableModule, CommonModule, TagModule, SelectModule, ButtonModule, InputTextModule, FormsModule,
     Dialog, SpinnerComponent, Ripple, InputNumberModule, PopoverModule, TooltipModule,
     IconFieldModule, InputIconModule, DrawerModule, TextareaModule],
  providers: [ConfirmationService],
  templateUrl: './client-info.component.html',
  styleUrl: './client-info.component.css'
})
export class ClientInfoComponent implements OnInit {
  showPopover(event: MouseEvent, popover: Popover){
    popover.show(event, event.currentTarget);
  }

  hidePopover(popover: Popover){
    popover.hide();
  }
  
  private clientService = inject(ClientService);
  private workoutService = inject(WorkoutService);
  private toastService = inject(ToastService);
  private accountService = inject(AccountService);
  private notificationService = inject(NotificationService);
  private bookingService = inject(BookingService);

  clients: ClientResponseDto[] | null = null;
  bookedSessionConfirmVisible: boolean = false;
  bookedSessionsToday: BookedSessionSlotViewDto[] = [];
  pendingQuickAddClient: ClientResponseDto | null = null;
  activityStatuses!: SelectItem[];
  clonedClients: { [s: string]: ClientResponseDto } = {};
  currentUserId: number = 0;

  trainerId : number = 0;
  deleteDialogVisible: boolean = false;
  addDialogVisible: boolean = false;
  newClientName : string = "";
  newActivity: boolean = true;
  newTotalBlockSessions : number = 0;
  deleteClientId: number = 0;
  deleteClientName: string = "";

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
    this.getClients();
  }

  onRowEditInit(client: ClientResponseDto) {
      this.clonedClients[client.id as number] = { ...client };
    }

  onRowEditSave(client: ClientResponseDto) {
      if (client.currentBlockSession >= 0 && client.totalBlockSessions > 0
        && client.id !== null && client.isActive !== null) {
          delete this.clonedClients[client.id as number];

          const newClient : ClientUpdateDto = {
            id: client.id,
            firstName: client.firstName,
            isActive: client.isActive,
            currentBlockSession: client.currentBlockSession,
            totalBlockSessions: client.totalBlockSessions
          }
          this.clientService.updateClient(newClient).subscribe({
            next: (response) => {
              this.toastService.showSuccess('Client updated', response.message);
              this.notificationService.refreshUnreadCount();
              this.getClients();
            },
            error: (response) => {
              this.toastService.showError("Couldn't update client", response.error.message);
            }
          })
      } else {
        this.toastService.showError("Couldn't update client", 'Check the session counts are filled in correctly.')
      }
  }

  onRowEditCancel(client: ClientResponseDto, index: number) {
      this.clients![index] = this.clonedClients[client.id as number];
      delete this.clonedClients[client.id as number];
  }

  onRowDelete(clientId: number){
    this.clientService.deleteClient(clientId).subscribe({
      next: (response) => {
        this.toastService.showSuccess('Client removed', response.message);
        this.deleteDialogVisible = false;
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
      }
    })
  }

  showDialogForDelete(clientId: number, clientName: string){
    this.deleteDialogVisible = true;
    this.deleteClientId = clientId;
    this.deleteClientName = clientName;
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

  // The header icon opens the drawer without a client, the row icon opens it on that client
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

  getActivities(isActive : boolean) : 'success' | 'danger' {
    return isActive ? 'success' : 'danger';
  }

  getActivityLabel(isActive: boolean) : string {
    return isActive ? 'Active' : 'Inactive';
  }

  getProgressPercentage(client: ClientResponseDto): number {
    if (!client.totalBlockSessions) return 0;
    return Math.round((client.currentBlockSession / client.totalBlockSessions) * 100);
  }

  getInitials(client: ClientResponseDto): string {
    const first = client.firstName?.charAt(0) ?? '';
    const second = client.surname?.charAt(0) ?? client.firstName?.charAt(1) ?? '';
    return (first + second).toUpperCase();
  }

  // Six evenly-spread, complementary pastel pairs - assigned by first-letter bucket so the
  // same client name always lands on the same colour.
  private readonly avatarColorPalette: string[] = [
    'bg-primary-fixed text-primary',
    'bg-secondary-fixed text-secondary',
    'bg-violet-100 text-violet-700',
    'bg-amber-100 text-amber-700',
    'bg-rose-100 text-rose-700',
    'bg-cyan-100 text-cyan-700'
  ];

  getAvatarColorClass(client: ClientResponseDto): string {
    const letter = (client.firstName?.charAt(0) ?? 'A').toUpperCase();
    const letterIndex = Math.max(0, letter.charCodeAt(0) - 'A'.charCodeAt(0));
    const bucketSize = 26 / this.avatarColorPalette.length;
    const index = Math.min(Math.floor(letterIndex / bucketSize), this.avatarColorPalette.length - 1);
    return this.avatarColorPalette[index];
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
