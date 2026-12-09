import { Component, Input } from '@angular/core';

export type KpiTone = 'neutral' | 'positive' | 'warning';

@Component({
  selector: 'app-kpi-card',
  templateUrl: './kpi-card.component.html'
})
export class KpiCardComponent {
  @Input({ required: true }) label = '';
  @Input({ required: true }) value: string | number = '';
  @Input() note: string | null = null;
  @Input() tone: KpiTone = 'neutral';
  @Input() detail: string | null = null;
  @Input() suffix: string | null = null;

  get noteColourClass(): string {
    switch (this.tone) {
      case 'positive':
        return 'text-success';
      case 'warning':
        return 'text-warning';
      default:
        return 'text-ink-muted';
    }
  }
}
