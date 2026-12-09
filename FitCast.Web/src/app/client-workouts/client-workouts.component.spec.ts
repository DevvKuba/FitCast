import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { Confirmation, ConfirmationService } from 'primeng/api';
import { AccountService } from '../services/account.service';
import { ClientService } from '../services/client.service';
import { NotificationService } from '../services/notification.service';
import { ToastService } from '../services/toast.service';
import { WorkoutService } from '../services/workout.service';
import { BookingService } from '../services/booking.service';
import { WorkoutResponseDto } from '../models/dtos/workout-response-dto';
import { toDateOnlyString } from '../helpers/date-only-helpers';

import { ClientWorkouts } from './client-workouts.component';

describe('ClientWorkouts', () => {
  let component: ClientWorkouts;
  let fixture: ComponentFixture<ClientWorkouts>;
  let workoutServiceSpy: jasmine.SpyObj<WorkoutService>;
  let toastServiceSpy: jasmine.SpyObj<ToastService>;

  const workoutRow: WorkoutResponseDto = {
    id: 1,
    clientName: 'Alex',
    workoutTitle: 'Push Day',
    sessionDate: '2026-04-14',
    currentBlockSession: 2,
    totalBlockSessions: 8,
    duration: 60,
    startDateTime: '2026-04-14T09:00:00.000Z',
    endDateTime: '2026-04-14T10:00:00.000Z'
  };

  beforeEach(async () => {
    workoutServiceSpy = jasmine.createSpyObj<WorkoutService>('WorkoutService', [
      'retrieveTrainerClientWorkouts',
      'updateWorkout',
      'deleteWorkout',
      'addWorkout'
    ]);
    workoutServiceSpy.retrieveTrainerClientWorkouts.and.returnValue(
      of({ success: true, message: 'ok', data: [workoutRow] })
    );
    workoutServiceSpy.updateWorkout.and.returnValue(of({ success: true, message: 'updated' }));
    workoutServiceSpy.deleteWorkout.and.returnValue(of({ success: true, message: 'deleted' }));
    workoutServiceSpy.addWorkout.and.returnValue(of({ success: true, message: 'added' }));

    await TestBed.configureTestingModule({
      imports: [ClientWorkouts],
      providers: [
        { provide: WorkoutService, useValue: workoutServiceSpy },
        { provide: AccountService, useValue: { currentUser: jasmine.createSpy('currentUser').and.returnValue({ id: 13 }) } },
        { provide: ClientService, useValue: jasmine.createSpyObj<ClientService>('ClientService', ['gatherClientNames']) },
        { provide: ToastService, useValue: jasmine.createSpyObj<ToastService>('ToastService', ['showSuccess', 'showError', 'showNeutral']) },
        { provide: NotificationService, useValue: jasmine.createSpyObj<NotificationService>('NotificationService', ['refreshUnreadCount']) },
        { provide: BookingService, useValue: jasmine.createSpyObj<BookingService>('BookingService', ['getClientSessionsOnDate']) }
      ]
    })
    .compileComponents();

    const clientService = TestBed.inject(ClientService) as jasmine.SpyObj<ClientService>;
    clientService.gatherClientNames.and.returnValue(of([]));
    toastServiceSpy = TestBed.inject(ToastService) as jasmine.SpyObj<ToastService>;

    fixture = TestBed.createComponent(ClientWorkouts);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  describe('table data behavior', () => {
    it('loads workouts on init', () => {
      expect(workoutServiceSpy.retrieveTrainerClientWorkouts).toHaveBeenCalled();
      expect(component.workouts?.length).toBe(1);
      expect(component.workouts?.[0].workoutTitle).toBe('Push Day');
    });

    it('clear() resets table filters and reloads workouts', () => {
      const tableClearSpy = jasmine.createSpy('clear');

      component.clear({ clear: tableClearSpy } as any);

      expect(tableClearSpy).toHaveBeenCalled();
      expect(workoutServiceSpy.retrieveTrainerClientWorkouts).toHaveBeenCalledTimes(2);
    });
  });

  describe('table value formatting', () => {
    it('formatDateForApi transforms Date into yyyy/MM/dd', () => {
      const formatted = component.formatDateForApi(new Date('2026-04-05T00:00:00.000Z'));

      expect(formatted).toBe('2026/04/05');
    });
  });

  describe('search and filters', () => {
    const otherRow: WorkoutResponseDto = { ...workoutRow, id: 2, clientName: 'Sam', workoutTitle: 'Leg Day' };

    beforeEach(() => {
      component.workouts = [workoutRow, otherRow];
    });

    it('applyFilters matches the workout title or the client name, ignoring case', () => {
      component.searchTerm = 'LEG';
      component.applyFilters();
      expect(component.filteredWorkouts.map(workout => workout.id)).toEqual([2]);

      component.searchTerm = 'alex';
      component.applyFilters();
      expect(component.filteredWorkouts.map(workout => workout.id)).toEqual([1]);
    });

    it('applyFilters keeps only the chosen client', () => {
      component.clientFilter = 'Sam';

      component.applyFilters();

      expect(component.filteredWorkouts.map(workout => workout.id)).toEqual([2]);
      expect(component.canClearFilters).toBeTrue();
    });

    it('applyFilters keeps only workouts inside the chosen period', () => {
      const recent = { ...workoutRow, id: 3, sessionDate: toDateOnlyString(new Date()) };
      component.workouts = [workoutRow, recent];
      component.today = new Date(2026, 4, 1);
      component.periodFilter = 30;

      component.applyFilters();

      expect(component.filteredWorkouts.map(workout => workout.id)).toEqual([1, 3]);

      component.today = new Date(2026, 5, 1);
      component.applyFilters();

      expect(component.filteredWorkouts.map(workout => workout.id)).toEqual([3]);
    });

    it('builds the client filter from the loaded workouts, sorted by name', () => {
      workoutServiceSpy.retrieveTrainerClientWorkouts.and.returnValue(
        of({ success: true, message: 'ok', data: [otherRow, workoutRow, { ...workoutRow, id: 4 }] })
      );

      component.displayWorkouts();

      expect(component.clientFilterOptions.map(option => option.value)).toEqual([null, 'Alex', 'Sam']);
    });

    it('clear() resets the search, filters and sorting', () => {
      component.searchTerm = 'leg';
      component.clientFilter = 'Sam';
      component.periodFilter = 7;
      component.isSorted = true;

      component.clear({ clear: jasmine.createSpy('clear') } as any);

      expect(component.searchTerm).toBe('');
      expect(component.clientFilter).toBeNull();
      expect(component.periodFilter).toBeNull();
      expect(component.isSorted).toBeFalse();
      expect(component.canClearFilters).toBeFalse();
    });
  });

  describe('summaries', () => {
    it('getWorkoutSummary counts the logged workouts', () => {
      expect(component.getWorkoutSummary()).toBe('1 workout logged · calendar sessions sync overnight');
    });

    it('getResultCountLabel shows the rows on the current page', () => {
      component.filteredWorkouts = Array.from({ length: 12 }, (_, index) => ({ ...workoutRow, id: index + 1 }));
      component.firstRowIndex = 10;

      expect(component.getResultCountLabel()).toBe('Showing 11–12 of 12');
    });

    it('getResultCountLabel reports no results for an empty search', () => {
      component.filteredWorkouts = [];

      expect(component.getResultCountLabel()).toBe('No results');
    });
  });

  describe('edit workout dialog', () => {
    it('opens on a copy of the workout with its session times', () => {
      component.openEditDialog(workoutRow);

      expect(component.editDialogVisible).toBeTrue();
      expect(component.editedWorkout?.workoutTitle).toBe('Push Day');
      expect(component.editedWorkout?.sessionDate).toEqual(new Date(2026, 3, 14));
      expect(component.editedWorkout?.start).toEqual(new Date(workoutRow.startDateTime!));
      expect(component.editedWorkout?.end).toEqual(new Date(workoutRow.endDateTime!));
    });

    it('starts workouts logged before session times with empty pickers', () => {
      const row = { ...workoutRow, startDateTime: undefined, endDateTime: undefined };

      component.openEditDialog(row);

      expect(component.editedWorkout?.start).toBeNull();
      expect(component.editedWorkout?.end).toBeNull();
      expect(component.formatSessionTimeRange(row)).toBe('–');
    });

    it('moving the start keeps the duration by moving the end', () => {
      component.openEditDialog(workoutRow);

      component.onEditStartTimeChange(new Date(2026, 3, 14, 7, 30));

      expect(component.editedWorkout?.end).toEqual(new Date(2026, 3, 14, 8, 30));
    });

    it('moving the end updates the duration', () => {
      component.openEditDialog(workoutRow);
      const start = component.editedWorkout!.start!;

      component.onEditEndTimeChange(new Date(start.getTime() + 45 * 60000));

      expect(component.editedWorkout?.duration).toBe(45);
    });

    it('saving sends the editable fields only, not the read-only session counts', () => {
      component.openEditDialog(workoutRow);
      component.editedWorkout!.start = new Date(2026, 3, 14, 9, 0);
      component.editedWorkout!.end = new Date(2026, 3, 14, 10, 0);

      component.saveWorkoutEdit();

      expect(workoutServiceSpy.updateWorkout).toHaveBeenCalledWith({
        id: workoutRow.id,
        workoutTitle: workoutRow.workoutTitle,
        sessionDate: workoutRow.sessionDate,
        duration: workoutRow.duration,
        startDateTime: new Date(2026, 3, 14, 9, 0).toISOString()
      });
      expect(component.editDialogVisible).toBeFalse();
      expect(workoutServiceSpy.retrieveTrainerClientWorkouts).toHaveBeenCalledTimes(2);
    });

    it('does not save without session times', () => {
      component.openEditDialog({ ...workoutRow, startDateTime: undefined, endDateTime: undefined });

      component.saveWorkoutEdit();

      expect(workoutServiceSpy.updateWorkout).not.toHaveBeenCalled();
      expect(toastServiceSpy.showError).toHaveBeenCalledWith("Couldn't update workout", 'Check every field is filled in correctly.');
      expect(component.editDialogVisible).toBeTrue();
    });
  });

  describe('delete confirm', () => {
    it('asks before deleting and deletes the workout once accepted', () => {
      const confirmationService = fixture.debugElement.injector.get(ConfirmationService);
      let confirmation: Confirmation | undefined;
      spyOn(confirmationService, 'confirm').and.callFake((options: Confirmation) => {
        confirmation = options;
        return confirmationService;
      });

      component.confirmDelete(workoutRow);

      expect(confirmation?.header).toBe('Delete Push Day?');
      expect(workoutServiceSpy.deleteWorkout).not.toHaveBeenCalled();

      confirmation?.accept?.();

      expect(workoutServiceSpy.deleteWorkout).toHaveBeenCalledWith(1);
      expect(workoutServiceSpy.retrieveTrainerClientWorkouts).toHaveBeenCalledTimes(2);
    });
  });

  describe('edit window lock', () => {
    it('locks workouts from a closed month', () => {
      const closed = new Date();
      closed.setMonth(closed.getMonth() - 3);

      expect(component.isLocked({ ...workoutRow, sessionDate: toDateOnlyString(closed) })).toBeTrue();
    });

    it('keeps today\'s workouts editable', () => {
      expect(component.isLocked({ ...workoutRow, sessionDate: toDateOnlyString(new Date()) })).toBeFalse();
    });
  });

  describe('add workout validation', () => {
    it('rejects an end time that is not after the start', () => {
      const start = new Date(2026, 3, 14, 10, 0);
      const end = new Date(2026, 3, 14, 9, 0);

      component.addNewWorkout({ id: 8, name: 'Alex' }, 'Push Day', new Date(), start, end, 60);

      expect(toastServiceSpy.showError).toHaveBeenCalledWith("Couldn't add workout", 'The end time must be after the start time.');
      expect(workoutServiceSpy.addWorkout).not.toHaveBeenCalled();
    });
  });

  describe('progress, length and avatar helpers', () => {
    it('getProgressPercentage rounds the current/total session ratio', () => {
      expect(component.getProgressPercentage(workoutRow)).toBe(25);
    });

    it('getProgressPercentage returns 0 when totalBlockSessions is missing', () => {
      expect(component.getProgressPercentage({ ...workoutRow, totalBlockSessions: undefined })).toBe(0);
    });

    it('getInitials uses the first letter of the client name', () => {
      expect(component.getInitials('Alex')).toBe('A');
    });

    it('getDurationTagClass uses the calendar\'s short, medium and long bands', () => {
      expect(component.getDurationTagClass(30)).toContain('duration-short');
      expect(component.getDurationTagClass(60)).toContain('duration-medium');
      expect(component.getDurationTagClass(90)).toContain('duration-long');
    });
  });
});
