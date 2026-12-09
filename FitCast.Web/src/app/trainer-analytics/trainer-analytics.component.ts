import { Component, inject, LOCALE_ID, OnInit } from '@angular/core';
import { CommonModule, formatCurrency, formatDate, getCurrencySymbol } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { CompleteTrainerAnalyticsDto } from '../models/dtos/complete-trainer-analytics-dto';
import { WeeklySessionsCount } from '../models/dtos/weekly-sessions-count';
import { TrainerService } from '../services/trainer.service';
import { AccountService } from '../services/account.service';
import { ToastService } from '../services/toast.service';
import { ChartModule } from 'primeng/chart';
import { ChartData, ChartOptions, Plugin } from 'chart.js';
import { WeekDays } from '../enums/weekdays';
import { SpinnerComponent } from "../spinner/spinner.component";
import { CurrentMonthTrainerAnalyticsDto } from '../models/dtos/current-month-trainer-analytics-dto';
import { DatePickerModule } from 'primeng/datepicker';
import { ButtonModule } from 'primeng/button';
import { SelectButtonModule } from 'primeng/selectbutton';
import { ProgressBarModule } from 'primeng/progressbar';
import { TagModule } from 'primeng/tag';
import { SelectItem } from 'primeng/api';
import { RouterLink } from '@angular/router';
import { AnalyticsMonthDto } from '../models/dtos/analytics-month-dto';
import { PageHeaderComponent } from '../shared/page-header/page-header.component';
import { KpiCardComponent, KpiTone } from '../shared/kpi-card/kpi-card.component';
import { EmptyStateComponent } from '../shared/empty-state/empty-state.component';

type AnalyticsViewMode = 'current' | 'past';

interface AnalyticsKpi {
  label: string;
  value: string | number;
  suffix: string | null;
  note: string | null;
  tone: KpiTone;
  detail: string | null;
}

interface ClientMovementRow {
  label: string;
  count: number;
  widthPercent: number;
  barClass: string;
}

interface WeeklyRhythmBar {
  dayLabel: string;
  sessions: number;
  multiplier: string;
  heightPx: number;
  barClass: string;
  multiplierClass: string;
}

interface WeekdayHighlight {
  dayName: string;
  sessionsLabel: string;
}

@Component({
  selector: 'app-trainer-analytics',
  imports: [CommonModule, FormsModule, ChartModule, SpinnerComponent, DatePickerModule, ButtonModule, SelectButtonModule, ProgressBarModule,
    TagModule, RouterLink, PageHeaderComponent, KpiCardComponent, EmptyStateComponent],
  templateUrl: './trainer-analytics.component.html',
  styleUrl: './trainer-analytics.component.css'
})
export class TrainerAnalyticsComponent implements OnInit{
  trainerService = inject(TrainerService);
  accountService = inject(AccountService);
  toastService = inject(ToastService);
  locale = inject(LOCALE_ID);

  viewMode: AnalyticsViewMode = 'current';

  viewModeOptions: SelectItem[] = [
    { label: 'This month', value: 'current' },
    { label: 'Past months', value: 'past' }
  ];

  currentMonthAnalyticsData: CurrentMonthTrainerAnalyticsDto | undefined;
  completeMonthAnalyticsData : CompleteTrainerAnalyticsDto | undefined;

  // Past months with recorded analytics, oldest first - the picker and arrows only move between these
  analyticsMonths: AnalyticsMonthDto[] = [];
  analyticsMonthsLoaded = false;
  selectedMonthIndex = -1;
  selectedMonthDate: Date | null = null;

  currencyCode = 'GBP';

  private chartColours = this.readChartColours();

  private readonly fullWeekdayNames = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'];

  ngOnInit(): void {
   this.retrieveCurrentMonthAnalytics();
   this.retrieveTrainerCurrency();
  }

  setViewMode(mode: AnalyticsViewMode): void {
    this.viewMode = mode;

    if (mode === 'past' && !this.analyticsMonthsLoaded) {
      this.retrieveAnalyticsMonths();
    }
  }

  get pageSubtitle(): string {
    if (this.viewMode === 'current') {
      return formatDate(new Date(), 'MMMM yyyy', this.locale) + ' so far · updates as sessions sync overnight';
    }
    return 'Closed months, compared with the month before';
  }

  get selectedMonth(): AnalyticsMonthDto | null {
    return this.selectedMonthIndex >= 0 ? this.analyticsMonths[this.selectedMonthIndex] : null;
  }

  get selectedMonthTotalDays(): number {
    if (!this.selectedMonth) return 0;
    return new Date(this.selectedMonth.year, this.selectedMonth.month, 0).getDate();
  }

  get firstSelectableMonthDate(): Date | null {
    return this.analyticsMonths.length > 0 ? this.toMonthDate(this.analyticsMonths[0]) : null;
  }

  get lastSelectableMonthDate(): Date | null {
    return this.analyticsMonths.length > 0 ? this.toMonthDate(this.analyticsMonths[this.analyticsMonths.length - 1]) : null;
  }

  get isPreviousMonthDisabled(): boolean {
    return this.selectedMonthIndex <= 0;
  }

  get isNextMonthDisabled(): boolean {
    return this.selectedMonthIndex >= this.analyticsMonths.length - 1;
  }

  goToPreviousMonth(): void {
    if (this.isPreviousMonthDisabled) return;
    this.selectMonth(this.selectedMonthIndex - 1);
  }

  goToNextMonth(): void {
    if (this.isNextMonthDisabled) return;
    this.selectMonth(this.selectedMonthIndex + 1);
  }

  onMonthPickerSelect(date: Date): void {
    const index = this.analyticsMonths.findIndex((month) => month.year === date.getFullYear() && month.month === date.getMonth() + 1);

    if (index === -1) {
      this.toastService.showNeutral('No analytics recorded', 'No sessions were recorded that month.');
      // Resets the picker back to the month still being shown
      this.selectedMonthDate = this.selectedMonth ? this.toMonthDate(this.selectedMonth) : null;
      return;
    }

    this.selectMonth(index);
  }

  retrieveAnalyticsMonths(): void {
    this.trainerService.getAnalyticsMonths().subscribe({
      next: (response) => {
        this.analyticsMonths = response.data ?? [];
        this.analyticsMonthsLoaded = true;

        if (this.analyticsMonths.length > 0) {
          this.selectMonth(this.analyticsMonths.length - 1);
        }
      },
      error: (response) => {
        this.toastService.showError("Couldn't load past months", response.error?.message);
      }
    })
  }

  retrieveTrainerCurrency(): void {
    this.trainerService.retrieveTrainerById().subscribe({
      next: (response) => {
        this.currencyCode = response.data?.defaultCurrency || 'GBP';
      }
    })
  }

  retrieveCurrentMonthAnalytics(){
    this.trainerService.getCurrentMonthsAnalytics().subscribe({
      next: (response) => {
        this.currentMonthAnalyticsData = response.data;
      },
      error: (response) => {
        this.toastService.showError("Couldn't load this month's analytics", response.error.message);
      }
    })
  }

  retrieveSpecificMonthAnalytics(month: number, year: number){
      this.completeMonthAnalyticsData = undefined;
      this.trainerService.getSpecificMonthAnalytics(month, year).subscribe({
        next: (response) => {
          this.completeMonthAnalyticsData = response.data;
        },
        error: (response) => {
          this.toastService.showError("Couldn't load that month's analytics", response.error.message);
        }
      })
  }

  // ---- Comparison month names ----

  get currentComparedMonthNotice(): string {
    const lastMonth = new Date(new Date().getFullYear(), new Date().getMonth() - 1, 1);
    return formatDate(lastMonth, 'MMMM', this.locale) + ' only has partial data, so these changes may be overstated.';
  }

  get pastComparedMonthNotice(): string {
    if (!this.selectedMonthDate) return '';
    return formatDate(this.monthBefore(this.selectedMonthDate), 'MMMM', this.locale) + ' only has partial data, so these changes may be overstated';
  }

  // ---- This month ----

  get currentEarnedKpi(): AnalyticsKpi | null {
    const data = this.currentMonthAnalyticsData;
    if (!data) return null;

    const change = data.comparison?.earnedRevenueChange;
    return this.buildKpi('Earned', this.formatMoney(data.totalRevenue), null,
      this.formatCurrentComparison(change, this.formatRevenueChange(change ?? 0)), change, 'value of sessions delivered');
  }

  get currentActivityKpis(): AnalyticsKpi[] {
    const data = this.currentMonthAnalyticsData;
    if (!data) return [];

    const comparison = data.comparison;
    return [
      this.buildKpi('Active clients', data.baseClients, null,
        this.formatCurrentComparison(comparison?.baseClientsChange, this.formatCountChange(comparison?.baseClientsChange ?? 0)),
        comparison?.baseClientsChange, 'total roster'),
      this.buildKpi('Sessions', data.monthlyClientSessions, null,
        this.formatCurrentComparison(comparison?.sessionsChange, this.formatCountChange(comparison?.sessionsChange ?? 0)),
        comparison?.sessionsChange, 'completed'),
      this.buildKpi('Worktime', this.formatWorktime(data.totalWorktimeMinutes), null,
        this.formatCurrentComparison(comparison?.worktimeMinutesChange, this.formatWorktimeChange(comparison?.worktimeMinutesChange ?? 0)),
        comparison?.worktimeMinutesChange, null),
      this.buildKpi('Revenue per working day', this.formatMoney(data.revenuePerWorkingDay), null, null, undefined, 'Earned ÷ days worked')
    ];
  }

  get currentCollectedAmount(): string {
    return this.currentMonthAnalyticsData ? this.formatMoney(this.currentMonthAnalyticsData.collectedRevenue) : '';
  }

  get currentOutstandingAmount(): string {
    return this.currentMonthAnalyticsData ? this.formatMoney(this.currentMonthAnalyticsData.outstandingRevenue) : '';
  }

  get currentCollectedPercent(): number {
    if (!this.currentMonthAnalyticsData) return 0;
    return this.getCollectedPercent(this.currentMonthAnalyticsData.collectedRevenue, this.currentMonthAnalyticsData.totalRevenue);
  }

  // ---- This month: sessions by weekday ----

  // The API leaves out weekdays with no sessions, so every day is filled in from Mon to Sun
  get weekdaySessionCounts(): WeeklySessionsCount[] {
    const counts = this.currentMonthAnalyticsData?.weeklySessionsCounts ?? [];
    const allDays: WeeklySessionsCount[] = [];

    for (let day = WeekDays.Mon; day <= WeekDays.Sun; day++) {
      const recorded = counts.find((count) => count.day === day);
      allDays.push({ day: day, totalSessions: recorded ? recorded.totalSessions : 0 });
    }
    return allDays;
  }

  get busiestWeekday(): WeekdayHighlight {
    const days = this.weekdaySessionCounts;
    let busiest = days[0];
    for (const day of days) {
      if (day.totalSessions > busiest.totalSessions) busiest = day;
    }
    return this.toWeekdayHighlight(busiest);
  }

  get quietestWeekday(): WeekdayHighlight {
    const days = this.weekdaySessionCounts;
    let quietest = days[0];
    for (const day of days) {
      if (day.totalSessions < quietest.totalSessions) quietest = day;
    }
    return this.toWeekdayHighlight(quietest);
  }

  currentMonthActivityChartOptions: ChartOptions<'bar'> = this.buildWeekdayChartOptions();

  weekdayChartPlugins: Plugin<'bar'>[] = [this.buildValueLabelPlugin()];

  get currentMonthActivityChartData(): ChartData<'bar'> {
    if (!this.currentMonthAnalyticsData) {
      return { labels: [], datasets: [] };
    }

    const days = this.weekdaySessionCounts;
    return {
      labels: days.map((day) => WeekDays[day.day]),
      datasets: [
        {
          data: days.map((day) => day.totalSessions),
          backgroundColor: days.map((day) => day.totalSessions === 0 ? this.chartColours.empty : this.chartColours.current),
          borderRadius: 4,
          borderSkipped: 'bottom',
          minBarLength: 2,
          maxBarThickness: 56
        }
      ]
    };
  }

  // ---- Past months ----

  get pastClientKpis(): AnalyticsKpi[] {
    const data = this.completeMonthAnalyticsData;
    if (!data) return [];

    const comparison = data.comparison;
    return [
      this.buildKpi('Active clients', data.baseClients,
        `${this.formatCountChange(data.netGrowth)} net (${this.formatCountChange(data.netGrowthPercentage)}%)`,
        this.formatPastComparison(comparison?.baseClientsChange, this.formatCountChange(comparison?.baseClientsChange ?? 0)),
        comparison?.baseClientsChange, null),
      this.buildKpi('Acquisitions', data.acquiredClients, `${data.acquisitionPercentage}% of roster`,
        this.formatPastComparison(comparison?.acquiredClientsChange, this.formatCountChange(comparison?.acquiredClientsChange ?? 0)),
        comparison?.acquiredClientsChange, null),
      this.buildKpi('Churned', data.churnedClients, `${data.churnPercentage}% churn`,
        this.formatPastComparison(comparison?.churnedClientsChange, this.formatCountChange(comparison?.churnedClientsChange ?? 0)),
        comparison?.churnedClientsChange, null, false),
      this.buildKpi('Sessions', data.totalClientSessions, `${data.averageSessionsPerClient} per client`,
        this.formatPastComparison(comparison?.sessionsChange, this.formatCountChange(comparison?.sessionsChange ?? 0)),
        comparison?.sessionsChange, null)
    ];
  }

  get clientMovementRows(): ClientMovementRow[] {
    const data = this.completeMonthAnalyticsData;
    if (!data) return [];

    const largest = Math.max(data.baseClients, data.acquiredClients, data.churnedClients, 1);
    return [
      { label: 'Active', count: data.baseClients, widthPercent: this.toPercent(data.baseClients, largest), barClass: 'bg-primary' },
      { label: 'Joined', count: data.acquiredClients, widthPercent: this.toPercent(data.acquiredClients, largest), barClass: 'bg-success' },
      { label: 'Left', count: data.churnedClients, widthPercent: this.toPercent(data.churnedClients, largest), barClass: 'bg-warning' }
    ];
  }

  get netChangeLabel(): string {
    const data = this.completeMonthAnalyticsData;
    if (!data) return '';

    const clientWord = Math.abs(data.netGrowth) === 1 ? 'client' : 'clients';
    return `${this.formatCountChange(data.netGrowth)} ${clientWord} (${this.formatCountChange(data.netGrowthPercentage)}%)`;
  }

  get netChangeClass(): string {
    return this.getToneClass(this.getChangeTone(this.completeMonthAnalyticsData?.netGrowth ?? 0));
  }

  // ---- Past months: weekly rhythm ----

  readonly weeklyRhythmBarAreaPx = 150;

  get weeklyRhythmBars(): WeeklyRhythmBar[] {
    const data = this.completeMonthAnalyticsData;
    if (!data) return [];

    const largestMultiplier = this.largestWeekdayMultiplier;
    const days = [...data.allWeekdays].sort((first, second) => first.day - second.day);
    return days.map((weekday) => {
      const isBusiest = data.busiestDays.some((busy) => busy.day === weekday.day);
      const isLightest = data.lightDays.some((light) => light.day === weekday.day);

      let barClass = 'bg-chart-past';
      if (isBusiest) barClass = 'bg-primary';
      else if (isLightest) barClass = 'bg-primary-100';

      return {
        dayLabel: WeekDays[weekday.day],
        sessions: weekday.totalSessions,
        multiplier: weekday.multiplier.toFixed(1),
        heightPx: Math.max(2, Math.round((weekday.multiplier / largestMultiplier) * this.weeklyRhythmBarAreaPx)),
        barClass: barClass,
        multiplierClass: isBusiest ? 'text-primary' : 'text-ink'
      };
    });
  }

  get averageDayLinePx(): number {
    return Math.round((1 / this.largestWeekdayMultiplier) * this.weeklyRhythmBarAreaPx);
  }

  get busiestDayNames(): string {
    return this.formatFullDayNames(this.completeMonthAnalyticsData?.busiestDays.map((pattern) => pattern.day) ?? []);
  }

  get lightestDayNames(): string {
    return this.formatFullDayNames(this.completeMonthAnalyticsData?.lightDays.map((pattern) => pattern.day) ?? []);
  }

  get pastRevenuePerWorkingDay(): string {
    return this.completeMonthAnalyticsData ? this.formatMoney(this.completeMonthAnalyticsData.revenuePerWorkingDay) : '';
  }

  get pastWorktime(): string {
    return this.completeMonthAnalyticsData ? this.formatWorktime(this.completeMonthAnalyticsData.totalWorktimeMinutes) : '';
  }

  get pastWorktimeComparison(): string | null {
    const change = this.completeMonthAnalyticsData?.comparison?.worktimeMinutesChange;
    return this.formatPastComparison(change, this.formatWorktimeChange(change ?? 0));
  }

  get pastWorktimeComparisonClass(): string {
    return this.getToneClass(this.getChangeTone(this.completeMonthAnalyticsData?.comparison?.worktimeMinutesChange ?? 0));
  }

  get pastEarnedComparison(): string | null {
    const change = this.completeMonthAnalyticsData?.comparison?.earnedRevenueChange;
    return this.formatPastComparison(change, this.formatRevenueChange(change ?? 0));
  }

  get pastEarnedComparisonClass(): string {
    return this.getToneClass(this.getChangeTone(this.completeMonthAnalyticsData?.comparison?.earnedRevenueChange ?? 0));
  }

  get pastEarnedAmount(): string {
    return this.completeMonthAnalyticsData ? this.formatMoney(this.completeMonthAnalyticsData.totalRevenue) : '';
  }

  get pastCollectedAmount(): string {
    return this.completeMonthAnalyticsData ? this.formatMoney(this.completeMonthAnalyticsData.collectedRevenue) : '';
  }

  get pastOutstandingAmount(): string {
    return this.completeMonthAnalyticsData ? this.formatMoney(this.completeMonthAnalyticsData.outstandingRevenue) : '';
  }

  get pastCollectedPercent(): number {
    if (!this.completeMonthAnalyticsData) return 0;
    return this.getCollectedPercent(this.completeMonthAnalyticsData.collectedRevenue, this.completeMonthAnalyticsData.totalRevenue);
  }

  // ---- Worktime formatting ----

  convertMinutesToDecimalHours(totalMinutes: number): number {
    return Math.round((totalMinutes / 60) * 10) / 10;
  }

  convertMinutesToHoursAndMinutes(totalMinutes: number): { hours: number; minutes: number } {
    const hours = Math.floor(totalMinutes / 60);
    const minutes = totalMinutes % 60;
    return { hours, minutes };
  }

  // ---- Month-on-month change indicators ----

  // Fewer churned clients is the improvement, so churn passes higherIsBetter = false
  getChangeTone(change: number, higherIsBetter: boolean = true): KpiTone {
    if (change === 0) return 'neutral';

    const isImprovement = higherIsBetter ? change > 0 : change < 0;
    return isImprovement ? 'positive' : 'warning';
  }

  formatCountChange(change: number): string {
    return this.changeSign(change) + Math.abs(change);
  }

  formatRevenueChange(change: number): string {
    const symbol = getCurrencySymbol(this.currencyCode, 'narrow');
    return this.changeSign(change) + formatCurrency(Math.abs(change), this.locale, symbol, this.currencyCode, '1.0-2');
  }

  formatWorktimeChange(changeMinutes: number): string {
    const time = this.convertMinutesToHoursAndMinutes(Math.abs(changeMinutes));
    return `${this.changeSign(changeMinutes)}${time.hours}h ${time.minutes}m`;
  }

  private selectMonth(index: number): void {
    this.selectedMonthIndex = index;
    const month = this.analyticsMonths[index];
    this.selectedMonthDate = this.toMonthDate(month);
    this.retrieveSpecificMonthAnalytics(month.month, month.year);
  }

  private changeSign(change: number): string {
    if (change > 0) return '+';
    if (change < 0) return '-';
    return '';
  }

  // The API's months are 1-12, JS Date months are 0-11
  private toMonthDate(month: AnalyticsMonthDto): Date {
    return new Date(month.year, month.month - 1, 1);
  }

  private monthBefore(date: Date): Date {
    return new Date(date.getFullYear(), date.getMonth() - 1, 1);
  }

  private buildKpi(label: string, value: string | number, suffix: string | null, note: string | null,
    change: number | undefined, detail: string | null, higherIsBetter: boolean = true): AnalyticsKpi {
    const tone = change === undefined ? 'neutral' : this.getChangeTone(change, higherIsBetter);
    const capitalisedDetail = detail && !note ? detail.charAt(0).toUpperCase() + detail.slice(1) : detail;
    return { label, value, suffix, note, tone, detail: capitalisedDetail };
  }

  private formatCurrentComparison(change: number | undefined, formattedChange: string): string | null {
    const lastMonth = this.monthBefore(new Date());
    return this.formatComparison(change, formattedChange, lastMonth);
  }

  private formatPastComparison(change: number | undefined, formattedChange: string): string | null {
    if (!this.selectedMonthDate) return null;
    return this.formatComparison(change, formattedChange, this.monthBefore(this.selectedMonthDate));
  }

  private formatComparison(change: number | undefined, formattedChange: string, comparedMonth: Date): string | null {
    if (change === undefined) return null;

    const monthName = formatDate(comparedMonth, 'MMM', this.locale);
    if (change === 0) return `Same as ${monthName}`;
    return `${formattedChange} vs ${monthName}`;
  }

  private getToneClass(tone: KpiTone): string {
    switch (tone) {
      case 'positive':
        return 'text-success';
      case 'warning':
        return 'text-warning';
      default:
        return 'text-ink-muted';
    }
  }

  private formatMoney(amount: number): string {
    const symbol = getCurrencySymbol(this.currencyCode, 'wide', this.locale);
    return formatCurrency(amount, this.locale, symbol, this.currencyCode, '1.0-2');
  }

  private formatWorktime(totalMinutes: number): string {
    const time = this.convertMinutesToHoursAndMinutes(totalMinutes);
    return `${time.hours}h ${time.minutes}m`;
  }

  private getCollectedPercent(collected: number, earned: number): number {
    if (earned <= 0) return 0;
    return Math.min(100, Math.round((collected / earned) * 100));
  }

  private toPercent(count: number, largest: number): number {
    return Math.round((count / largest) * 100);
  }

  // At least 1, so the dashed average-day line never sits above the bar area
  private get largestWeekdayMultiplier(): number {
    const multipliers = this.completeMonthAnalyticsData?.allWeekdays.map((weekday) => weekday.multiplier) ?? [];
    return Math.max(1, ...multipliers);
  }

  private formatFullDayNames(days: WeekDays[]): string {
    return days.map((day) => this.fullWeekdayNames[day - 1]).join(', ');
  }

  private toWeekdayHighlight(day: WeeklySessionsCount): WeekdayHighlight {
    let sessionsLabel = 'No sessions';
    if (day.totalSessions === 1) sessionsLabel = '1 session';
    if (day.totalSessions > 1) sessionsLabel = `${day.totalSessions} sessions`;

    return { dayName: this.fullWeekdayNames[day.day - 1], sessionsLabel };
  }

  private readChartColours(): { current: string; empty: string; ink: string; mutedText: string; grid: string } {
    const rootStyle = getComputedStyle(document.documentElement);
    return {
      current: rootStyle.getPropertyValue('--p-chart-current').trim(),
      empty: rootStyle.getPropertyValue('--p-content-border-color').trim(),
      ink: rootStyle.getPropertyValue('--p-text-color').trim(),
      mutedText: rootStyle.getPropertyValue('--p-text-muted-color').trim(),
      grid: rootStyle.getPropertyValue('--p-surface-100').trim()
    };
  }

  private buildWeekdayChartOptions(): ChartOptions<'bar'> {
    return {
      responsive: true,
      maintainAspectRatio: false,
      layout: { padding: { top: 24 } },
      plugins: {
        legend: { display: false },
        tooltip: { enabled: false }
      },
      scales: {
        x: { grid: { display: false }, border: { color: this.chartColours.empty }, ticks: { color: this.chartColours.mutedText } },
        y: { beginAtZero: true, border: { display: false }, grid: { color: this.chartColours.grid }, ticks: { display: false, precision: 0 } }
      }
    };
  }

  // Draws each bar's value above it, since the y axis labels are hidden
  private buildValueLabelPlugin(): Plugin<'bar'> {
    return {
      id: 'barValueLabels',
      afterDatasetsDraw: (chart) => {
        const context = chart.ctx;
        const values = chart.data.datasets[0]?.data ?? [];
        const bars = chart.getDatasetMeta(0).data;

        context.save();
        context.font = '600 12px "Hanken Grotesk", sans-serif';
        context.fillStyle = this.chartColours.ink;
        context.textAlign = 'center';
        context.textBaseline = 'bottom';
        bars.forEach((bar, index) => {
          context.fillText(String(values[index]), bar.x, bar.y - 6);
        });
        context.restore();
      }
    };
  }
}
