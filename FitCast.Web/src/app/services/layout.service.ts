import { Injectable, signal } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class LayoutService {
  private sidebarStorageKey = 'sidebarCollapsed';

  sidebarCollapsed = signal<boolean>(localStorage.getItem(this.sidebarStorageKey) === 'true');

  toggleSidebar() {
    const collapsed = !this.sidebarCollapsed();
    this.sidebarCollapsed.set(collapsed);
    localStorage.setItem(this.sidebarStorageKey, String(collapsed));
  }
}
