import { Component, inject, OnInit } from '@angular/core';
import { Table, TableModule } from 'primeng/table';
import { CommonModule } from '@angular/common';
import { ButtonModule } from 'primeng/button';
import { WorkoutResponseDto } from '../models/dtos/workout-response-dto';
import { WorkoutService } from '../services/workout.service';
import { SpinnerComponent } from "../spinner/spinner.component";
import { AccountService } from '../services/account.service';
import { InputTextModule } from 'primeng/inputtext';
import { Dialog } from 'primeng/dialog';
import { FormsModule } from '@angular/forms';
import { AutoCompleteModule } from 'primeng/autocomplete';
import { ClientService } from '../services/client.service';
import { DatePicker } from 'primeng/datepicker';
import { InputNumberModule } from 'primeng/inputnumber';
import { ToastService } from '../services/toast.service';
import { NotificationService } from '../services/notification.service';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { TooltipModule } from 'primeng/tooltip';
import { BookingService } from '../services/booking.service';
import { BookedSessionSlotViewDto } from '../models/dtos/booked-session-slot-view-dto';
import { WorkoutAddDto } from '../models/dtos/workout-add-dto';
import { parseDateOnly, toDateOnlyString } from '../helpers/date-only-helpers';
import { addMinutes, atClockTime, combineDateAndTime, minutesBetweenClockTimes } from '../helpers/session-time-helpers';
import { getEarliestEditableDate, isWorkoutDateLocked } from '../helpers/workout-edit-window-helpers';
import { ConfirmationService, MenuItem, SelectItem } from 'primeng/api';
import { SelectModule } from 'primeng/select';
import { TagModule } from 'primeng/tag';
import { Menu, MenuModule } from 'primeng/menu';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { PageHeaderComponent } from '../shared/page-header/page-header.component';
import { EmptyStateComponent } from '../shared/empty-state/empty-state.component';

interface EditedWorkout {
    id: number;
    workoutTitle: string;
    sessionDate: Date;
    start: Date | null;
    end: Date | null;
    duration: number;
}

@Component({
  selector: 'app-client-workouts',
  imports: [TableModule, CommonModule, ButtonModule, SpinnerComponent, InputTextModule,
     Dialog, FormsModule, AutoCompleteModule, DatePicker, InputNumberModule, IconFieldModule, InputIconModule, TooltipModule,
     SelectModule, TagModule, MenuModule, ConfirmDialogModule, PageHeaderComponent, EmptyStateComponent],
  providers: [ConfirmationService],
  templateUrl: './client-workouts.component.html'
})
export class ClientWorkouts implements OnInit {
    workouts: WorkoutResponseDto[] | null = null;
    filteredWorkouts: WorkoutResponseDto[] = [];
    searchTerm: string = "";
    clientFilter: string | null = null;
    periodFilter: number | null = null;
    isSorted: boolean = false;
    firstRowIndex: number = 0;
    rowsPerPage: number = 10;
    rowMenuItems: MenuItem[] = [];
    clientFilterOptions: SelectItem[] = [];
    periodFilterOptions: SelectItem[] = [
        { label: 'All time', value: null },
        { label: 'Last 7 days', value: 7 },
        { label: 'Last 30 days', value: 30 },
        { label: 'Last 90 days', value: 90 }
    ];

    addDialogVisible: boolean = false;
    editDialogVisible: boolean = false;
    editedWorkout: EditedWorkout | null = null;

    selectedClient: { id: number, name: string } = { id: 0, name: "" };
    workoutTitle: string = "";
    sessionDate: Date = new Date();
    sessionStartTime: Date = atClockTime(new Date(), 12, 0);
    sessionEndTime: Date = atClockTime(new Date(), 13, 0);
    workoutDuration: number = 60;
    currentUserId: number = 0;

    // Workouts before this date belong to a closed month, so they can't be added, edited or removed
    today: Date = new Date();
    earliestEditableDate: Date = getEarliestEditableDate(this.today);

    clients: { id: number, name: string }[] = [];

    bookedSessionConfirmVisible: boolean = false;
    bookedSessionsOnDate: BookedSessionSlotViewDto[] = [];
    pendingWorkout: WorkoutAddDto | null = null;

    private workoutService = inject(WorkoutService);
    private accountService = inject(AccountService);
    private clientService = inject(ClientService);
    private notificationService = inject(NotificationService);
    private toastService = inject(ToastService);
    private bookingService = inject(BookingService);
    private confirmationService = inject(ConfirmationService);

    ngOnInit() {
        this.currentUserId = this.accountService.currentUser()?.id ?? 0;
        this.displayWorkouts();
    }

    clear(table: Table) {
        table.clear();
        this.searchTerm = "";
        this.clientFilter = null;
        this.periodFilter = null;
        this.isSorted = false;
        this.firstRowIndex = 0;
        this.displayWorkouts();
    }

    onSortChange() {
        this.isSorted = true;
    }

    applyFilters() {
        const search = this.searchTerm.trim().toLowerCase();
        const periodStart = this.getPeriodStartDate();

        this.filteredWorkouts = (this.workouts ?? []).filter(workout =>
            (search === '' || workout.workoutTitle.toLowerCase().includes(search) || workout.clientName.toLowerCase().includes(search))
            && (this.clientFilter === null || workout.clientName === this.clientFilter)
            && (periodStart === null || parseDateOnly(workout.sessionDate) >= periodStart));
        this.firstRowIndex = 0;
    }

    get canClearFilters(): boolean {
        return this.isSorted || this.searchTerm.trim() !== '' || this.clientFilter !== null || this.periodFilter !== null;
    }

    getWorkoutSummary(): string {
        const total = this.workouts?.length ?? 0;
        return `${total} workout${total === 1 ? '' : 's'} logged · calendar sessions sync overnight`;
    }

    getResultCountLabel(): string {
        const total = this.filteredWorkouts.length;
        if (total === 0) return 'No results';

        const firstShown = this.firstRowIndex + 1;
        const lastShown = Math.min(this.firstRowIndex + this.rowsPerPage, total);
        return `Showing ${firstShown}–${lastShown} of ${total}`;
    }

    openRowMenu(event: MouseEvent, menu: Menu, workout: WorkoutResponseDto) {
        this.rowMenuItems = [
            { label: 'Edit workout', icon: 'pi pi-pencil', command: () => this.openEditDialog(workout) },
            { separator: true },
            { label: 'Delete workout', icon: 'pi pi-trash', styleClass: 'menu-item-danger', command: () => this.confirmDelete(workout) }
        ];
        menu.toggle(event);
    }

    // Workouts logged before session times existed start with empty pickers for the trainer to fill in
    openEditDialog(workout: WorkoutResponseDto) {
        const start = workout.startDateTime ? new Date(workout.startDateTime) : null;
        let end: Date | null = null;
        if (start) {
            end = workout.endDateTime ? new Date(workout.endDateTime) : addMinutes(start, workout.duration);
        }

        this.editedWorkout = {
            id: workout.id,
            workoutTitle: workout.workoutTitle,
            sessionDate: parseDateOnly(workout.sessionDate),
            start: start,
            end: end,
            duration: workout.duration
        };
        this.editDialogVisible = true;
    }

    saveWorkoutEdit() {
        const workout = this.editedWorkout;
        if (!workout || workout.workoutTitle.trim() === '' || !workout.sessionDate || !workout.start || !workout.end
            || minutesBetweenClockTimes(workout.start, workout.end) <= 0 || !workout.duration || workout.duration <= 0) {
            this.toastService.showError("Couldn't update workout", 'Check every field is filled in correctly.');
            return;
        }

        const updatedInfo = {
            id: workout.id,
            workoutTitle: workout.workoutTitle,
            sessionDate: toDateOnlyString(workout.sessionDate),
            duration: workout.duration,
            startDateTime: combineDateAndTime(workout.sessionDate, workout.start).toISOString()
        }
        this.workoutService.updateWorkout(updatedInfo).subscribe({
            next: (response) => {
                this.editDialogVisible = false;
                this.toastService.showSuccess('Workout updated', response.message);
                this.displayWorkouts();
            },
            error: (response) => {
                this.toastService.showError("Couldn't update workout", response.error?.message ?? 'The workout couldn\'t be updated. Please try again.');
            }
        })
    }

    confirmDelete(workout: WorkoutResponseDto) {
        this.confirmationService.confirm({
            header: `Delete ${workout.workoutTitle}?`,
            message: `This removes ${workout.clientName}'s workout from your log. This can't be undone.`,
            acceptLabel: 'Delete workout',
            rejectLabel: 'Cancel',
            acceptButtonProps: { severity: 'danger' },
            rejectButtonProps: { severity: 'secondary', outlined: true },
            accept: () => this.onRowDelete(workout.id)
        });
    }

    onRowDelete(workoutId: number) {
        this.workoutService.deleteWorkout(workoutId).subscribe({
            next: (response) => {
                this.toastService.showSuccess('Workout removed', response.message);
                this.displayWorkouts();
            },
            error: (response) => {
                this.toastService.showError("Couldn't remove workout", response.error.message);
            }
        })
    }

    // Before adding, checks whether the client already has a calendar session that day, which the nightly sync will log anyway
    addNewWorkout(selectedClient: { id: number, name: string }, workoutTitle: string, sessionDate: Date | undefined,
        startTime: Date | null, endTime: Date | null, duration: number | null) {
        if (!this.validateWorkoutAddFields(selectedClient, workoutTitle, sessionDate, startTime, endTime, duration)) {
            return;
        }

        const newWorkout: WorkoutAddDto = {
            workoutTitle: workoutTitle,
            clientName: selectedClient.name,
            clientId: selectedClient.id,
            sessionDate: this.formatDateForApi(sessionDate),
            duration: duration ?? 0,
            startDateTime: combineDateAndTime(sessionDate!, startTime!).toISOString()
        }

        this.bookingService.getClientSessionsOnDate(selectedClient.id, toDateOnlyString(sessionDate!)).subscribe({
            next: (response) => {
                const bookedSessions = response.data ?? [];

                if (bookedSessions.length === 0) {
                    this.submitNewWorkout(newWorkout);
                    return;
                }

                this.pendingWorkout = newWorkout;
                this.bookedSessionsOnDate = bookedSessions;
                this.bookedSessionConfirmVisible = true;
            },
            error: (response) => {
                this.toastService.showError("Couldn't add workout", response.error?.message ?? 'The client\'s booked sessions couldn\'t be checked.');
            }
        });
    }

    confirmAddWorkoutDespiteBooking() {
        this.bookedSessionConfirmVisible = false;
        if (this.pendingWorkout) {
            this.submitNewWorkout(this.pendingWorkout);
        }
    }

    submitNewWorkout(newWorkout: WorkoutAddDto) {
        this.workoutService.addWorkout(newWorkout).subscribe({
            next: (response) => {
                this.addDialogVisible = false;
                this.toastService.showSuccess('Workout added', response.message);
                this.displayWorkouts();
                this.notificationService.refreshUnreadCount();
            },
            error: (response) => {
                this.toastService.showError("Couldn't add workout", response.error.message);
            }
        })
    }

    displayWorkouts() {
        this.workoutService.retrieveTrainerClientWorkouts().subscribe({
            next: (response) => {
                this.workouts = response.data ?? [];
                this.clientFilterOptions = this.buildClientFilterOptions(this.workouts);
                this.applyFilters();
            },
            error: (response) => {
                this.toastService.showError("Couldn't load workouts", response.error.message);
            }
        });
    }

    showDialogForAdd() {
        this.gatherClientNames();
        this.addDialogVisible = true;
    }

    // Start and duration move the end time; the end time sets the duration
    onAddStartTimeChange(start: Date | null) {
        if (start && this.workoutDuration > 0) {
            this.sessionEndTime = addMinutes(start, this.workoutDuration);
        }
    }

    onAddDurationChange(duration: number | null) {
        if (this.sessionStartTime && duration && duration > 0) {
            this.sessionEndTime = addMinutes(this.sessionStartTime, duration);
        }
    }

    onAddEndTimeChange(end: Date | null) {
        if (!end || !this.sessionStartTime) return;

        const minutes = minutesBetweenClockTimes(this.sessionStartTime, end);
        if (minutes > 0) {
            this.workoutDuration = minutes;
        }
    }

    onEditStartTimeChange(start: Date | null) {
        if (this.editedWorkout && start && this.editedWorkout.duration > 0) {
            this.editedWorkout.end = addMinutes(start, this.editedWorkout.duration);
        }
    }

    onEditDurationChange(duration: number | null) {
        if (this.editedWorkout && this.editedWorkout.start && duration && duration > 0) {
            this.editedWorkout.end = addMinutes(this.editedWorkout.start, duration);
        }
    }

    onEditEndTimeChange(end: Date | null) {
        if (!this.editedWorkout || !end || !this.editedWorkout.start) return;

        const minutes = minutesBetweenClockTimes(this.editedWorkout.start, end);
        if (minutes > 0) {
            this.editedWorkout.duration = minutes;
        }
    }

    formatSessionTime(utcDateTime: string): string {
        return new Date(utcDateTime).toLocaleTimeString('en-GB', { hour: '2-digit', minute: '2-digit' });
    }

    isLocked(workout: WorkoutResponseDto): boolean {
        return isWorkoutDateLocked(parseDateOnly(workout.sessionDate), this.today);
    }

    formatSessionTimeRange(workout: WorkoutResponseDto): string {
        if (!workout.startDateTime || !workout.endDateTime) return '–';
        return `${this.formatSessionTime(workout.startDateTime)} – ${this.formatSessionTime(workout.endDateTime)}`;
    }

    formatDateForApi(date: Date | undefined): string {
        if (!date) return '';

        const day = date.getDate().toString().padStart(2, '0');
        const month = (date.getMonth() + 1).toString().padStart(2, '0');
        const year = date.getFullYear();

        return `${year}/${month}/${day}`;
    }

    gatherClientNames() {
        this.clientService.gatherClientNames().subscribe({
            next: (response) => {
                this.clients = response
            }
        });
    }

    validateWorkoutAddFields(selectedClient: { id: number, name: string }, workoutTitle: string, sessionDate: Date | undefined,
        startTime: Date | null, endTime: Date | null, duration: number | null): boolean {
        if (!selectedClient.id || !selectedClient.name || selectedClient.name.trim() === '') {
            this.toastService.showError("Couldn't add workout", 'Select a client from the list.');
            return false;
        }

        if (!workoutTitle || workoutTitle.trim() === '') {
            this.toastService.showError("Couldn't add workout", 'Enter a workout title.');
            return false;
        }

        if (!sessionDate) {
            this.toastService.showError("Couldn't add workout", 'Choose a session date.');
            return false;
        }

        if (!startTime || !endTime) {
            this.toastService.showError("Couldn't add workout", 'Choose a start and end time.');
            return false;
        }

        if (minutesBetweenClockTimes(startTime, endTime) <= 0) {
            this.toastService.showError("Couldn't add workout", 'The end time must be after the start time.');
            return false;
        }

        if (!duration || duration === null || duration <= 0) {
            this.toastService.showError("Couldn't add workout", 'Enter a duration of at least one minute.');
            return false;
        }

        return true;
    }

    getProgressPercentage(workout: WorkoutResponseDto): number {
        if (!workout.totalBlockSessions) return 0;
        return Math.round(((workout.currentBlockSession ?? 0) / workout.totalBlockSessions) * 100);
    }

    // Same length bands as the calendar: under 45 minutes, under 75, then longer
    getDurationTagClass(duration: number): string {
        if (duration < 45) return '!bg-duration-short/10 !text-duration-short';
        if (duration < 75) return '!bg-duration-medium/10 !text-duration-medium';
        return '!bg-duration-long/10 !text-duration-long';
    }

    getInitials(clientName: string): string {
        return (clientName?.charAt(0) ?? '').toUpperCase();
    }

    private getPeriodStartDate(): Date | null {
        if (this.periodFilter === null) return null;

        const start = new Date(this.today.getFullYear(), this.today.getMonth(), this.today.getDate());
        start.setDate(start.getDate() - this.periodFilter);
        return start;
    }

    private buildClientFilterOptions(workouts: WorkoutResponseDto[]): SelectItem[] {
        const clientNames = [...new Set(workouts.map(workout => workout.clientName))].sort();
        return [
            { label: 'All clients', value: null },
            ...clientNames.map(name => ({ label: name, value: name }))
        ];
    }
}
