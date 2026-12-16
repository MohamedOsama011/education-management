import { Component, OnInit, inject, signal } from '@angular/core';
import { HealthService } from './core/health/health.service';

type ConnectivityState = 'checking' | 'reachable' | 'unreachable';

@Component({
  selector: 'app-root',
  template: `
    <main class="shell">
      <h1>{{ title }}</h1>
      <p class="subtitle">Solution foundation — no business features are enabled.</p>

      <section class="health" aria-live="polite">
        <h2>API connectivity</h2>
        <p data-testid="health-status" class="status" [attr.data-state]="status()">
          {{ statusLabel() }}
        </p>
        <button type="button" (click)="refresh()">Check again</button>
      </section>
    </main>
  `,
  styles: `
    :host {
      display: block;
      min-height: 100dvh;
      font-family: system-ui, sans-serif;
    }

    .shell {
      margin: 0 auto;
      max-width: 40rem;
      padding: 4rem 1.5rem;
    }

    h1 {
      margin: 0 0 0.5rem;
      font-size: 2rem;
    }

    .subtitle {
      margin: 0 0 2rem;
      color: #4b5563;
    }

    .health {
      border: 1px solid #d1d5db;
      border-radius: 0.5rem;
      padding: 1.5rem;
    }

    .health h2 {
      margin: 0 0 0.75rem;
      font-size: 1.1rem;
    }

    .status {
      margin: 0 0 1rem;
      font-weight: 600;
    }

    .status[data-state='reachable'] {
      color: #047857;
    }

    .status[data-state='unreachable'] {
      color: #b91c1c;
    }

    .status[data-state='checking'] {
      color: #4b5563;
    }

    button {
      border: 1px solid #9ca3af;
      border-radius: 0.375rem;
      background: transparent;
      padding: 0.5rem 1rem;
      cursor: pointer;
    }
  `,
})
export class AppComponent implements OnInit {
  protected readonly title = 'Education Management';
  private readonly healthService = inject(HealthService);
  protected readonly status = signal<ConnectivityState>('checking');

  public ngOnInit(): void {
    this.refresh();
  }

  protected refresh(): void {
    this.status.set('checking');
    this.healthService
      .isReady()
      .subscribe((ready) => this.status.set(ready ? 'reachable' : 'unreachable'));
  }

  protected statusLabel(): string {
    switch (this.status()) {
      case 'reachable':
        return 'API reachable — database ready';
      case 'unreachable':
        return 'API unreachable — database not ready';
      default:
        return 'Checking API connectivity…';
    }
  }
}
