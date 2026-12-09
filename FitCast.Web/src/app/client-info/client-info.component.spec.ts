import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { Confirmation, ConfirmationService } from 'primeng/api';
import { AccountService } from '../services/account.service';
import { ClientService } from '../services/client.service';
import { NotificationService } from '../services/notification.service';
import { ToastService } from '../services/toast.service';
import { WorkoutService } from '../services/workout.service';
import { BookingService } from '../services/booking.service';
import { ClientResponseDto } from '../models/dtos/client-response-dto';

import { ClientInfoComponent } from './client-info.component';

describe('ClientInfoComponent', () => {
  let component: ClientInfoComponent;
  let fixture: ComponentFixture<ClientInfoComponent>;
  let accountServiceMock: { currentUser: jasmine.Spy };
  let clientServiceSpy: jasmine.SpyObj<ClientService>;
  let toastServiceSpy: jasmine.SpyObj<ToastService>;

  const createClient = (id: number, firstName: string): ClientResponseDto => ({
    id,
    firstName,
    createdAt: '2026-04-14T00:00:00.000Z',
    isActive: true,
    currentBlockSession: 1,
    totalBlockSessions: 8
  });

  beforeEach(async () => {
    accountServiceMock = {
      currentUser: jasmine.createSpy('currentUser').and.returnValue({ id: 11 })
    };

    clientServiceSpy = jasmine.createSpyObj<ClientService>('ClientService', [
      'getAllTrainerClients',
      'updateClient',
      'deleteClient',
      'addClient',
      'updateClientNotes'
    ]);
    clientServiceSpy.getAllTrainerClients.and.returnValue(
      of({ success: true, message: 'ok', data: [createClient(1, 'Alex')] })
    );
    clientServiceSpy.updateClient.and.returnValue(of({ success: true, message: 'updated' }));
    clientServiceSpy.deleteClient.and.returnValue(of({ success: true, message: 'deleted' }));
    clientServiceSpy.addClient.and.returnValue(of({ success: true, message: 'added' }));

    await TestBed.configureTestingModule({
      imports: [ClientInfoComponent],
      providers: [
        { provide: AccountService, useValue: accountServiceMock },
        { provide: ClientService, useValue: clientServiceSpy },
        { provide: WorkoutService, useValue: jasmine.createSpyObj<WorkoutService>('WorkoutService', ['quickAddWorkout']) },
        { provide: ToastService, useValue: jasmine.createSpyObj<ToastService>('ToastService', ['showSuccess', 'showError']) },
        { provide: NotificationService, useValue: jasmine.createSpyObj<NotificationService>('NotificationService', ['refreshUnreadCount']) },
        { provide: BookingService, useValue: jasmine.createSpyObj<BookingService>('BookingService', ['getClientSessionsOnDate']) }
      ]
    })
    .compileComponents();

    toastServiceSpy = TestBed.inject(ToastService) as jasmine.SpyObj<ToastService>;

    fixture = TestBed.createComponent(ClientInfoComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  describe('table data behavior', () => {
    it('loads trainer clients on init', () => {
      expect(clientServiceSpy.getAllTrainerClients).toHaveBeenCalled();
      expect(component.clients?.length).toBe(1);
      expect(component.clients?.[0].firstName).toBe('Alex');
    });

    it('clear() resets table filters and refreshes clients', () => {
      const clearSpy = jasmine.createSpy('clear');

      component.clear({ clear: clearSpy } as any);

      expect(clearSpy).toHaveBeenCalled();
      expect(clientServiceSpy.getAllTrainerClients).toHaveBeenCalledTimes(2);
    });

    it('clear() also resets the search and sorting', () => {
      component.searchTerm = 'al';
      component.isSorted = true;
      component.firstRowIndex = 10;

      component.clear({ clear: jasmine.createSpy('clear') } as any);

      expect(component.searchTerm).toBe('');
      expect(component.isSorted).toBeFalse();
      expect(component.firstRowIndex).toBe(0);
      expect(component.canClearFilters).toBeFalse();
    });
  });

  describe('search and summaries', () => {
    beforeEach(() => {
      component.clients = [createClient(1, 'Alex'), { ...createClient(2, 'Sam'), isActive: false }, createClient(3, 'Alana')];
    });

    it('applySearch keeps clients whose first name contains the term, ignoring case', () => {
      component.searchTerm = '  AL ';

      component.applySearch();

      expect(component.filteredClients.map(client => client.id)).toEqual([1, 3]);
      expect(component.canClearFilters).toBeTrue();
    });

    it('applySearch returns to the first page', () => {
      component.firstRowIndex = 10;

      component.applySearch();

      expect(component.firstRowIndex).toBe(0);
    });

    it('sorting makes the filters clearable', () => {
      component.onSortChange();

      expect(component.canClearFilters).toBeTrue();
    });

    it('getRosterSummary counts every client and the active ones', () => {
      expect(component.getRosterSummary()).toBe('3 clients · 2 active');
    });

    it('getRosterSummary uses the singular for one client', () => {
      component.clients = [createClient(1, 'Alex')];

      expect(component.getRosterSummary()).toBe('1 client · 1 active');
    });

    it('getResultCountLabel shows the rows on the current page', () => {
      component.filteredClients = Array.from({ length: 12 }, (_, index) => createClient(index + 1, 'Client'));
      component.firstRowIndex = 10;

      expect(component.getResultCountLabel()).toBe('Showing 11–12 of 12');
    });

    it('getResultCountLabel reports no results for an empty search', () => {
      component.filteredClients = [];

      expect(component.getResultCountLabel()).toBe('No results');
    });
  });

  describe('edit client dialog', () => {
    it("opens on a copy of the client's editable fields", () => {
      const client = createClient(2, 'Sam');

      component.openEditDialog(client);

      expect(component.editDialogVisible).toBeTrue();
      expect(component.editedClient).toEqual({
        id: 2,
        firstName: 'Sam',
        isActive: true,
        currentBlockSession: 1,
        totalBlockSessions: 8
      });
    });

    it('saving sends the edited client, closes the dialog and reloads the roster', () => {
      component.openEditDialog(createClient(2, 'Sam'));
      component.editedClient!.totalBlockSessions = 10;

      component.saveClientEdit();

      expect(clientServiceSpy.updateClient).toHaveBeenCalledWith(jasmine.objectContaining({ id: 2, totalBlockSessions: 10 }));
      expect(component.editDialogVisible).toBeFalse();
      expect(clientServiceSpy.getAllTrainerClients).toHaveBeenCalledTimes(2);
    });

    it('does not save a block with no sessions', () => {
      component.openEditDialog(createClient(2, 'Sam'));
      component.editedClient!.totalBlockSessions = 0;

      component.saveClientEdit();

      expect(clientServiceSpy.updateClient).not.toHaveBeenCalled();
      expect(toastServiceSpy.showError).toHaveBeenCalledWith("Couldn't update client", 'Check the session counts are filled in correctly.');
      expect(component.editDialogVisible).toBeTrue();
    });
  });

  describe('delete confirm', () => {
    it('asks before deleting and deletes the client once accepted', () => {
      const confirmationService = fixture.debugElement.injector.get(ConfirmationService);
      let confirmation: Confirmation | undefined;
      spyOn(confirmationService, 'confirm').and.callFake((options: Confirmation) => {
        confirmation = options;
        return confirmationService;
      });

      component.confirmDelete(createClient(2, 'Sam'));

      expect(confirmation?.header).toBe('Delete Sam?');
      expect(clientServiceSpy.deleteClient).not.toHaveBeenCalled();

      confirmation?.accept?.();

      expect(clientServiceSpy.deleteClient).toHaveBeenCalledWith(2);
      expect(clientServiceSpy.getAllTrainerClients).toHaveBeenCalledTimes(2);
    });
  });

  describe('table status labels', () => {
    it('returns active styling + label for active clients', () => {
      expect(component.getActivities(true)).toBe('success');
      expect(component.getActivityLabel(true)).toBe('Active');
    });

    it('returns inactive styling + label for inactive clients', () => {
      expect(component.getActivities(false)).toBe('secondary');
      expect(component.getActivityLabel(false)).toBe('Inactive');
    });
  });

  describe('roster display helpers', () => {
    it('getProgressPercentage rounds the current/total session ratio', () => {
      expect(component.getProgressPercentage(createClient(4, 'Jordan'))).toBe(13);
    });

    it('getProgressPercentage returns 0 when totalBlockSessions is falsy', () => {
      const client = { ...createClient(5, 'Casey'), totalBlockSessions: 0 };

      expect(component.getProgressPercentage(client)).toBe(0);
    });

    it('getInitials uses first name + surname when surname is present', () => {
      const client = { ...createClient(6, 'Morgan'), surname: 'Lee' };

      expect(component.getInitials(client)).toBe('ML');
    });

    it('getInitials falls back to the first two letters of the first name', () => {
      expect(component.getInitials(createClient(7, 'Morgan'))).toBe('MO');
    });

    it('getAddedLabel reports days for recent clients', () => {
      const threeDaysAgo = new Date(Date.now() - 3 * 24 * 60 * 60 * 1000).toISOString();

      expect(component.getAddedLabel(threeDaysAgo)).toBe('Added 3 days ago');
    });

    it('getAddedLabel reports weeks for clients added over a week ago', () => {
      const twoWeeksAgo = new Date(Date.now() - 15 * 24 * 60 * 60 * 1000).toISOString();

      expect(component.getAddedLabel(twoWeeksAgo)).toBe('Added 2 weeks ago');
    });

    it('isBlockComplete is true once every session in the block is used', () => {
      expect(component.isBlockComplete({ ...createClient(8, 'Amanda'), currentBlockSession: 8 })).toBeTrue();
      expect(component.isBlockComplete(createClient(9, 'Aaron'))).toBeFalse();
    });
  });

  describe('client notes drawer', () => {
    beforeEach(() => {
      component.clients = [{ ...createClient(1, 'Alex'), notes: 'Left knee injury' }, createClient(2, 'Sam')];
    });

    it('the row icon opens the drawer on that client with their saved notes', () => {
      component.openNotes(component.clients![0]);

      expect(component.notesDrawerVisible).toBeTrue();
      expect(component.notesClient?.id).toBe(1);
      expect(component.notesDraft).toBe('Left knee injury');
    });

    it('the header icon opens the drawer without a client', () => {
      component.openNotes(null);

      expect(component.notesDrawerVisible).toBeTrue();
      expect(component.notesClient).toBeNull();
    });

    it('only counts trimmed edits as changes', () => {
      component.openNotes(component.clients![0]);

      component.notesDraft = 'Left knee injury  ';
      expect(component.notesChanged).toBeFalse();

      component.notesDraft = 'Left knee injury, avoid lunges';
      expect(component.notesChanged).toBeTrue();
    });

    it('closing with unsaved changes asks before discarding', () => {
      component.openNotes(component.clients![0]);
      component.notesDraft = 'changed';

      component.requestCloseNotes();
      expect(component.discardNotesDialogVisible).toBeTrue();
      expect(component.notesDrawerVisible).toBeTrue();

      component.discardNotesChanges();
      expect(component.notesDrawerVisible).toBeFalse();
      expect(component.notesDraft).toBe('Left knee injury');
    });

    it('closing without changes closes straight away', () => {
      component.openNotes(component.clients![1]);

      component.requestCloseNotes();

      expect(component.discardNotesDialogVisible).toBeFalse();
      expect(component.notesDrawerVisible).toBeFalse();
    });

    it('saving sends the draft and updates the roster copy', () => {
      clientServiceSpy.updateClientNotes.and.returnValue(of({ success: true, message: "Sam's notes saved." }));
      component.openNotes(component.clients![1]);
      component.notesDraft = '  Goal: 5k run ';

      component.saveNotes();

      expect(clientServiceSpy.updateClientNotes).toHaveBeenCalledWith({ clientId: 2, notes: '  Goal: 5k run ' });
      expect(component.clients![1].notes).toBe('Goal: 5k run');
      expect(component.hasNotes(component.clients![1])).toBeTrue();
      expect(component.notesChanged).toBeFalse();
    });

    it('hasNotes ignores blank notes', () => {
      expect(component.hasNotes({ ...createClient(3, 'Jo'), notes: '   ' })).toBeFalse();
      expect(component.hasNotes(createClient(4, 'Kim'))).toBeFalse();
    });
  });

  describe('documentation: how these simple table tests work', () => {
    it('checks class-level table behavior without relying on PrimeNG DOM internals', () => {
      component.clients = [createClient(3, 'Taylor')];

      expect(component.clients[0].firstName).toBe('Taylor');
      expect(component.getActivityLabel(component.clients[0].isActive)).toBe('Active');
    });
  });
});
