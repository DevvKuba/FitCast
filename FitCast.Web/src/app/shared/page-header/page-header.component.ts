import { Component, Input } from '@angular/core';

@Component({
  selector: 'app-page-header',
  templateUrl: './page-header.component.html',
  host: { '[attr.title]': 'null' }
})
export class PageHeaderComponent {
  @Input({ required: true }) title = '';
  @Input() subtitle: string | null = null;
}
