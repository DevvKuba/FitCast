import { Component, Input } from '@angular/core';

@Component({
  selector: 'app-empty-state',
  templateUrl: './empty-state.component.html',
  host: { '[attr.title]': 'null' }
})
export class EmptyStateComponent {
  @Input({ required: true }) icon = '';
  @Input({ required: true }) title = '';
  @Input() body: string | null = null;
}
