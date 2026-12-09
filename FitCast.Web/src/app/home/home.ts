import { Component, inject, OnInit } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { ChartModule } from 'primeng/chart';
import { Chart, ChartData, ChartOptions, registerables } from 'chart.js';
import { AccountService } from '../services/account.service';
import { LogoComponent } from '../shared/logo/logo.component';
import { KpiCardComponent, KpiTone } from '../shared/kpi-card/kpi-card.component';

Chart.register(...registerables);

interface LandingFeature {
  icon: string;
  title: string;
  description: string;
}

interface LandingStep {
  title: string;
  description: string;
}

interface PreviewKpi {
  label: string;
  value: string;
  note: string;
  tone: KpiTone;
}

@Component({
  selector: 'app-home',
  imports: [RouterLink, ButtonModule, ChartModule, LogoComponent, KpiCardComponent],
  templateUrl: './home.html',
  styleUrl: './home.css'
})
export class Home implements OnInit {
  accountService = inject(AccountService);

  currentYear = new Date().getFullYear();

  features: LandingFeature[] = [
    { icon: 'pi-calendar', title: 'Calendar and bookings', description: 'A week view built for coaching. Recurring series, quick add from a client, and sessions coloured by length.' },
    { icon: 'pi-wallet', title: 'Clients and payments', description: 'Track block sessions, who has paid and who owes, with notes on injuries, goals and preferences.' },
    { icon: 'pi-chart-bar', title: 'Revenue analytics', description: 'See earned, collected and outstanding at a glance, month by month, with the clients who still owe you.' }
  ];

  steps: LandingStep[] = [
    { title: 'Add your clients', description: 'Enter each client and the size of their current block. Notes stay with them.' },
    { title: 'Book your week', description: 'Create sessions and recurring series on the calendar. Finished sessions log themselves overnight.' },
    { title: 'Watch the numbers', description: 'Analytics update as you train, so you always know where the month stands.' }
  ];

  // Illustrative figures for the hero preview, not live data.
  previewKpis: PreviewKpi[] = [
    { label: 'Earned this month', value: '£4,860', note: '£620 more than last month', tone: 'positive' },
    { label: 'Collected', value: '£4,120', note: '85% of earned', tone: 'neutral' },
    { label: 'Outstanding', value: '£740', note: '3 clients owe you', tone: 'warning' }
  ];

  earnedByMonthChartData: ChartData<'bar'> | undefined;
  earnedByMonthChartOptions: ChartOptions<'bar'> | undefined;

  ngOnInit() {
    this.buildEarnedByMonthChart();
  }

  buildEarnedByMonthChart() {
    const rootStyle = getComputedStyle(document.documentElement);
    const currentColour = rootStyle.getPropertyValue('--p-chart-current').trim();
    const pastColour = rootStyle.getPropertyValue('--p-chart-past').trim();
    const mutedTextColour = rootStyle.getPropertyValue('--p-text-muted-color').trim();
    const gridColour = rootStyle.getPropertyValue('--p-surface-100').trim();

    this.earnedByMonthChartData = {
      labels: ['Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'],
      datasets: [
        {
          data: [3620, 3910, 4180, 3980, 4240, 4860],
          backgroundColor: [pastColour, pastColour, pastColour, pastColour, pastColour, currentColour],
          borderRadius: 6,
          borderSkipped: false,
          maxBarThickness: 48
        }
      ]
    };

    this.earnedByMonthChartOptions = {
      responsive: true,
      maintainAspectRatio: false,
      plugins: {
        legend: { display: false },
        tooltip: { enabled: false }
      },
      scales: {
        x: { grid: { display: false }, ticks: { color: mutedTextColour } },
        y: { beginAtZero: true, grid: { color: gridColour }, ticks: { color: mutedTextColour, callback: (value) => '£' + value } }
      }
    };
  }
}
