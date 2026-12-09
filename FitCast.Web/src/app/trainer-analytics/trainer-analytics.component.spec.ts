import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { WeekDays } from '../enums/weekdays';
import { CompleteTrainerAnalyticsDto } from '../models/dtos/complete-trainer-analytics-dto';
import { CurrentMonthTrainerAnalyticsDto } from '../models/dtos/current-month-trainer-analytics-dto';
import { AnalyticsMonthDto } from '../models/dtos/analytics-month-dto';
import { MonthComparisonDto } from '../models/dtos/month-comparison-dto';
import { AccountService } from '../services/account.service';
import { ToastService } from '../services/toast.service';
import { TrainerService } from '../services/trainer.service';

import { TrainerAnalyticsComponent } from './trainer-analytics.component';

describe('TrainerAnalyticsComponent', () => {
  let component: TrainerAnalyticsComponent;
  let trainerServiceSpy: jasmine.SpyObj<TrainerService>;
  let accountServiceMock: { currentUser: jasmine.Spy };
  let toastServiceSpy: jasmine.SpyObj<ToastService>;

  const sampleCurrentMonth: CurrentMonthTrainerAnalyticsDto = {
    baseClients: 12,
    monthlyClientSessions: 72,
    totalRevenue: 2880,
    collectedRevenue: 2400,
    outstandingRevenue: 480,
    totalWorktimeMinutes: 4320,
    revenuePerWorkingDay: 144,
    weeklySessionsCounts: [
      { day: WeekDays.Mon, totalSessions: 10 },
      { day: WeekDays.Wed, totalSessions: 14 }
    ]
  };

  const sampleCompleteMonth: CompleteTrainerAnalyticsDto = {
    recordedDays: 31,
    isPartialMonth: false,
    baseClients: 12,
    acquiredClients: 4,
    acquisitionPercentage: 33,
    churnedClients: 2,
    churnPercentage: 16,
    netGrowth: 2,
    netGrowthPercentage: 17,
    averageSessionsPerClient: 6,
    totalClientSessions: 72,
    sessionsPrice: 40,
    monthlyWorkingDays: 20,
    totalRevenue: 2880,
    collectedRevenue: 2400,
    outstandingRevenue: 480,
    revenuePerWorkingDay: 144,
    revenuePerWorkingWeek: 720,
    totalWorktimeMinutes: 4320,
    averageDailyWorktime: 60,
    averageWeeklyWorktime: 300,
    allWeekdays: [
      { day: WeekDays.Mon, totalSessions: 10, multiplier: 1.2 },
      { day: WeekDays.Wed, totalSessions: 14, multiplier: 1.5 },
      { day: WeekDays.Sun, totalSessions: 5, multiplier: 0.9 }
    ],
    busiestDays: [{ day: WeekDays.Wed, totalSessions: 14, multiplier: 1.5 }],
    lightDays: [{ day: WeekDays.Sun, totalSessions: 5, multiplier: 0.9 }]
  };

  // Oldest first, as the API returns them; September is only partly recorded
  const sampleMonths: AnalyticsMonthDto[] = [
    { year: 2026, month: 9, recordedDays: 12, isPartial: true },
    { year: 2026, month: 10, recordedDays: 31, isPartial: false }
  ];

  const sampleComparison: MonthComparisonDto = {
    baseClientsChange: 1,
    sessionsChange: -4,
    earnedRevenueChange: 200,
    worktimeMinutesChange: 30,
    acquiredClientsChange: 2,
    churnedClientsChange: 0,
    comparedMonthIsPartial: false
  };

  beforeEach(async () => {
    trainerServiceSpy = jasmine.createSpyObj<TrainerService>('TrainerService', [
      'getCurrentMonthsAnalytics',
      'getSpecificMonthAnalytics',
      'getAnalyticsMonths',
      'retrieveTrainerById'
    ]);
    trainerServiceSpy.getCurrentMonthsAnalytics.and.returnValue(
      of({ success: true, message: 'ok', data: sampleCurrentMonth })
    );
    trainerServiceSpy.getSpecificMonthAnalytics.and.returnValue(
      of({ success: true, message: 'ok', data: sampleCompleteMonth })
    );
    trainerServiceSpy.getAnalyticsMonths.and.returnValue(
      of({ success: true, message: 'ok', data: sampleMonths })
    );
    trainerServiceSpy.retrieveTrainerById.and.returnValue(
      of({ success: true, message: 'ok', data: { firstName: 'john', timeZoneId: 'Europe/London', calendarSyncEnabled: true, defaultCurrency: 'EUR' } })
    );

    accountServiceMock = {
      currentUser: jasmine.createSpy('currentUser').and.returnValue({ id: 22 })
    };

    toastServiceSpy = jasmine.createSpyObj<ToastService>('ToastService', ['showError', 'showNeutral']);

    TestBed.configureTestingModule({
      providers: [
        { provide: TrainerService, useValue: trainerServiceSpy },
        { provide: AccountService, useValue: accountServiceMock },
        { provide: ToastService, useValue: toastServiceSpy }
      ]
    });

    component = TestBed.runInInjectionContext(() => new TrainerAnalyticsComponent());
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  describe('view mode', () => {
    it('defaults to current month', () => {
      expect(component.viewMode).toBe('current');
    });

    it('loads the recorded months and opens the latest one the first time it switches to past', () => {
      component.setViewMode('past');

      expect(trainerServiceSpy.getAnalyticsMonths).toHaveBeenCalledTimes(1);
      expect(trainerServiceSpy.getSpecificMonthAnalytics).toHaveBeenCalledWith(10, 2026);
      expect(component.completeMonthAnalyticsData).toEqual(sampleCompleteMonth);
    });

    it('does not reload the months on a second switch once already loaded', () => {
      component.setViewMode('past');
      trainerServiceSpy.getAnalyticsMonths.calls.reset();
      trainerServiceSpy.getSpecificMonthAnalytics.calls.reset();

      component.setViewMode('current');
      component.setViewMode('past');

      expect(trainerServiceSpy.getAnalyticsMonths).not.toHaveBeenCalled();
      expect(trainerServiceSpy.getSpecificMonthAnalytics).not.toHaveBeenCalled();
    });

    it('selects no month when nothing has been recorded yet', () => {
      trainerServiceSpy.getAnalyticsMonths.and.returnValue(of({ success: true, message: 'ok', data: [] }));

      component.setViewMode('past');

      expect(component.analyticsMonthsLoaded).toBeTrue();
      expect(component.selectedMonth).toBeNull();
      expect(trainerServiceSpy.getSpecificMonthAnalytics).not.toHaveBeenCalled();
    });
  });

  describe('month navigation', () => {
    beforeEach(() => {
      component.setViewMode('past');
      trainerServiceSpy.getSpecificMonthAnalytics.calls.reset();
    });

    it('disables the next arrow on the latest recorded month', () => {
      expect(component.isNextMonthDisabled).toBeTrue();
      expect(component.isPreviousMonthDisabled).toBeFalse();
    });

    it('goToPreviousMonth moves to the previous recorded month and refetches', () => {
      component.goToPreviousMonth();

      expect(component.selectedMonth).toEqual(sampleMonths[0]);
      expect(trainerServiceSpy.getSpecificMonthAnalytics).toHaveBeenCalledWith(9, 2026);
      expect(component.isPreviousMonthDisabled).toBeTrue();
    });

    it('goToNextMonth is a no-op on the latest recorded month', () => {
      component.goToNextMonth();

      expect(trainerServiceSpy.getSpecificMonthAnalytics).not.toHaveBeenCalled();
    });

    it('picking a month without analytics keeps the current month and says so', () => {
      component.onMonthPickerSelect(new Date(2026, 7, 1));

      expect(toastServiceSpy.showNeutral).toHaveBeenCalled();
      expect(component.selectedMonth).toEqual(sampleMonths[1]);
      expect(trainerServiceSpy.getSpecificMonthAnalytics).not.toHaveBeenCalled();
    });

    it('picking a recorded month loads it', () => {
      component.onMonthPickerSelect(new Date(2026, 8, 15));

      expect(trainerServiceSpy.getSpecificMonthAnalytics).toHaveBeenCalledWith(9, 2026);
    });

    it('reports how many of a partial month\'s days were recorded', () => {
      component.goToPreviousMonth();

      expect(component.selectedMonth?.isPartial).toBeTrue();
      expect(component.selectedMonthTotalDays).toBe(30);
    });
  });

  describe('change indicators', () => {
    it('gives rises a positive tone, drops a warning tone and no change a neutral one', () => {
      expect(component.getChangeTone(3)).toBe('positive');
      expect(component.getChangeTone(-2)).toBe('warning');
      expect(component.getChangeTone(0)).toBe('neutral');
    });

    it('reverses the tones for churn, where fewer is better', () => {
      expect(component.getChangeTone(-1, false)).toBe('positive');
      expect(component.getChangeTone(2, false)).toBe('warning');
    });

    it('formats counts, revenue and worktime with a sign', () => {
      expect(component.formatCountChange(3)).toBe('+3');
      expect(component.formatCountChange(-2)).toBe('-2');
      expect(component.formatRevenueChange(-120)).toBe('-£120');
      expect(component.formatWorktimeChange(135)).toBe('+2h 15m');
    });

    it('uses the trainer\'s currency once it has loaded', () => {
      component.retrieveTrainerCurrency();

      expect(component.currencyCode).toBe('EUR');
      expect(component.formatRevenueChange(50)).toBe('+€50');
    });

    it('names the compared month in past month notes, and says when nothing changed', () => {
      trainerServiceSpy.getSpecificMonthAnalytics.and.returnValue(
        of({ success: true, message: 'ok', data: { ...sampleCompleteMonth, comparison: sampleComparison } })
      );
      component.setViewMode('past');

      const notes = component.pastClientKpis.map((kpi) => kpi.note);

      expect(notes).toEqual(['+1 vs Sep', '+2 vs Sep', 'Same as Sep', '-4 vs Sep']);
    });

    it('leaves the note empty and capitalises the detail when there is no comparison', () => {
      component.currentMonthAnalyticsData = sampleCurrentMonth;

      const earned = component.currentEarnedKpi!;

      expect(earned.note).toBeNull();
      expect(earned.detail).toBe('Value of sessions delivered');
    });
  });

  describe('this month', () => {
    it('fills in every weekday from Mon to Sun, with zero for days the API left out', () => {
      component.currentMonthAnalyticsData = sampleCurrentMonth;

      const chartData = component.currentMonthActivityChartData;

      expect(chartData.labels).toEqual(['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun']);
      expect(chartData.datasets[0].data).toEqual([10, 0, 14, 0, 0, 0, 0]);
    });

    it('returns an empty chart when the data has not loaded', () => {
      component.currentMonthAnalyticsData = undefined;

      expect(component.currentMonthActivityChartData).toEqual({ labels: [], datasets: [] });
    });

    it('names the busiest and quietest weekday', () => {
      component.currentMonthAnalyticsData = sampleCurrentMonth;

      expect(component.busiestWeekday).toEqual({ dayName: 'Wednesday', sessionsLabel: '14 sessions' });
      expect(component.quietestWeekday).toEqual({ dayName: 'Tuesday', sessionsLabel: 'No sessions' });
    });

    it('shows collected as a whole percentage of earned', () => {
      component.currentMonthAnalyticsData = sampleCurrentMonth;

      expect(component.currentCollectedPercent).toBe(83);
    });
  });

  describe('past months', () => {
    beforeEach(() => {
      component.completeMonthAnalyticsData = sampleCompleteMonth;
    });

    it('scales client movement bars to the largest count', () => {
      const rows = component.clientMovementRows;

      expect(rows.map((row) => row.label)).toEqual(['Active', 'Joined', 'Left']);
      expect(rows.map((row) => row.count)).toEqual([12, 4, 2]);
      expect(rows.map((row) => row.widthPercent)).toEqual([100, 33, 17]);
    });

    it('describes the net change in clients', () => {
      expect(component.netChangeLabel).toBe('+2 clients (+17%)');
    });

    it('scales weekly rhythm bars to the largest multiplier and colours busiest and lightest days', () => {
      const bars = component.weeklyRhythmBars;

      expect(bars.map((bar) => bar.dayLabel)).toEqual(['Mon', 'Wed', 'Sun']);
      expect(bars.map((bar) => bar.heightPx)).toEqual([120, 150, 90]);
      expect(bars.map((bar) => bar.barClass)).toEqual(['bg-chart-past', 'bg-primary', 'bg-primary-100']);
      expect(bars[1].multiplier).toBe('1.5');
    });

    it('places the average day line at 1.0x of the bar scale', () => {
      expect(component.averageDayLinePx).toBe(100);
    });

    it('names the busiest and lightest days in full', () => {
      expect(component.busiestDayNames).toBe('Wednesday');
      expect(component.lightestDayNames).toBe('Sunday');
    });

    it('returns no bars or rows when the data has not loaded', () => {
      component.completeMonthAnalyticsData = undefined;

      expect(component.weeklyRhythmBars).toEqual([]);
      expect(component.clientMovementRows).toEqual([]);
    });
  });

  describe('formatting helpers', () => {
    it('convertMinutesToDecimalHours rounds to one decimal place', () => {
      expect(component.convertMinutesToDecimalHours(95)).toBe(1.6);
    });

    it('convertMinutesToHoursAndMinutes splits into whole hours and remainder minutes', () => {
      expect(component.convertMinutesToHoursAndMinutes(125)).toEqual({ hours: 2, minutes: 5 });
    });
  });
});
