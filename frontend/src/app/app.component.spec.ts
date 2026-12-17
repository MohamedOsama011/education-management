import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AppComponent } from './app.component';

describe('AppComponent', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AppComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('creates the shell', () => {
    const fixture = TestBed.createComponent(AppComponent);

    expect(fixture.componentInstance).toBeTruthy();
  });

  it('shows the reachable state when readiness is healthy', async () => {
    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();

    httpMock.expectOne('/api/v1/health/ready').flush('Healthy', { status: 200, statusText: 'OK' });

    await fixture.whenStable();
    fixture.detectChanges();

    const status = fixture.nativeElement.querySelector('[data-testid="health-status"]');
    expect(status?.textContent).toContain('reachable');
  });

  it('shows the unreachable state when readiness fails', async () => {
    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();

    httpMock
      .expectOne('/api/v1/health/ready')
      .flush('Unhealthy', { status: 503, statusText: 'Service Unavailable' });

    await fixture.whenStable();
    fixture.detectChanges();

    const status = fixture.nativeElement.querySelector('[data-testid="health-status"]');
    expect(status?.textContent).toContain('unreachable');
  });
});
