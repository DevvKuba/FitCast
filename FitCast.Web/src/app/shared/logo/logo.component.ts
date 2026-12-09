import { Component, Input } from '@angular/core';

@Component({
  selector: 'app-logo',
  templateUrl: './logo.component.html'
})
export class LogoComponent {
  @Input() markSize = 28;
  @Input() onDark = false;

  get markSource(): string {
    return this.onDark ? 'assets/images/fitcast-mark-on-dark.svg' : 'assets/images/fitcast-icon.svg';
  }

  get wordmarkSize(): number {
    return Math.round(this.markSize * 0.65);
  }
}
